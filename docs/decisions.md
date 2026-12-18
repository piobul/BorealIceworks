# Architecture Decisions Record (ADR) – Boreal Iceworks

This document records the core architectural and design decisions for **Boreal Iceworks** (*Keep the Core Cool. Keep the Route Open.*). Every decision includes a plain-language summary and a one-line Polish summary so the design can be defended directly during coursework reviews.

**Source-of-truth priority on documentation conflicts:**
1. PlantUML diagrams (`docs/uml/*.puml`)
2. English Markdown documentation (`README.md`, `docs/*.md`)
3. Legacy Polish architecture file (`docs/architektura_techniczna_projektu_icebreaker_inc.md`, marked superseded)

---

## Decisions

### D1. Fixed Physics Timestep with Accumulator
* **Decision:** `SimulationFacade.Update(realDeltaSeconds)` never feeds raw frame time directly into physics. It adds `realDeltaSeconds * speedMultiplier * GameSecondsPerRealSecond` to an internal accumulator (`accumulatorSeconds`) and runs physics in constant increments of `FixedStepSeconds` (default: `1.0` simulation second) while `accumulatorSeconds >= FixedStepSeconds`. Processing per frame is capped at `MaxStepsPerUpdate` (default: `20`); if the cap is reached, excess accumulated time is discarded and a warning is recorded in `ISimulationEventLog`. While paused, nothing is added to the accumulator.
* **In plain words:** Physics always moves forward in equal small slices, regardless of how fast or slow the computer renders frames. A sudden lag spike cannot destabilize or explode the reactor math.
* **Why:** Guarantees determinism, repeatability in automated tests (the same inputs always produce the same state), safe `1x` / `2x` / `3x` speed multipliers, and protection against large frame-time spikes.
* **Consequence for code:** Every physics method in `BorealIceworks.Core` accepts a fixed `dt` (`fixedDtSeconds`) and never reads the system clock.
* **PL:** Fizyka działa w stałych krokach czasu (akumulator z limitem kroków na klatkę), dzięki czemu lagi i zmiany prędkości symulacji nie psują obliczeń i testy są powtarzalne.

### D2. Time Scale and SI Units
* **Decision:** Use SI units exclusively across the domain model: simulation time in seconds (`s`), power in megawatts (`MW`, distinguishing thermal `MWt` and electrical `MWe`), temperature in degrees Celsius (`°C`), length in meters (`m`), mass in kilograms (`kg`), and energy in megajoules (`MJ`). Every physical field and property carries a unit suffix (for example `CoreTemperatureC`, `ThermalPowerMw`, `ThicknessMeters`, `MassKg`, `WaterReserveKg`, `WindSpeedMs`, `HalfLifeSeconds`). The default clock scale is `GameSecondsPerRealSecond = 60` (1 real minute at `1x` equals 1 simulation hour), configurable in JSON. All contract deadlines are stored in simulation seconds (`deadlineSeconds`).
* **In plain words:** The whole codebase shares one measurement system and one agreed clock speed. Everyone immediately knows whether a number means meters, kilograms, seconds, or megawatts.
* **Why:** Xenon poisoning unfolds over hours while pipe freezing can happen in minutes; without a shared time scale and consistent units, gameplay parameters cannot be balanced reliably.
* **Consequence for code:** Legacy step-based deadlines, kilometers, liters, knots, and megawatt-hours in the domain layer are converted to SI suffixes (`deadlineSeconds`, `requiredDistanceMeters`, `waterReserveKg`, `windSpeedMs`, `requiredEnergyMj`).
* **PL:** W całej symulacji używamy jednostek SI z przyrostkiem w nazwie pola oraz jednej skali czasu (domyślnie 1 minuta realna = 1 godzina gry), co ułatwia balans fizyki i eliminuje pomyłki jednostek.

### D3. Injected Random Source
* **Decision:** Introduce `IRandomSource` with `double NextDouble();` and a concrete implementation `SeededRandomSource(int seed)`, injected through constructors. `BorealIceworks.Core` never calls `new Random()` or `Random.Shared`. Randomness for radar measurement noise, emergency generation, and weather variation flows exclusively through this interface.
* **In plain words:** All "luck" in the simulation comes from a single object initialized with a known starting seed. Given the same seed, the exact same sequence of random events happens again.
* **Why:** Makes unit tests deterministic and repeatable, enables save/load to preserve future outcomes, and makes voyage replays possible.
* **Consequence for code:** `RadarFogOfWarProxy`, emergency event generation, and `WeatherState` accept `IRandomSource` in their constructors.
* **PL:** Cała losowość trafia przez wstrzykiwany interfejs `IRandomSource` z ziarnem (seedem), dzięki czemu testy są powtarzalne i zapis gry odtwarza tę samą przyszłość.

### D4. Single Domain Event Log
* **Decision:** Introduce `ISimulationEventLog` with `Record(SimulationEvent e)` and `IReadOnlyList<SimulationEvent> Events`. `SimulationEvent` is an immutable record containing `(SimTimeSeconds, Category, Severity, Message)`. The **Observer** pattern remains in place: both `AlarmSystem` and `BlackBoxLogger` implement `ISensorObserver` and write threshold events to `ISimulationEventLog`. `CommandQueue`, emergency events, accumulator overflow warnings, and reactor state transitions also record entries in this same log.
* **In plain words:** Everything important gets written into one shared notebook with an exact timestamp. The alarm panel, the final debrief report, and the safety score all read from that single notebook.
* **Why:** Eliminates duplicate, drifting event histories and establishes a single source of truth for the alarm HUD, the Black Box report, and the `A`–`F` safety rating.
* **Consequence for code:** The voyage safety rating (`A`–`F`) is computed directly from `ISimulationEventLog` rather than from separate ad-hoc counters.
* **PL:** Jeden wspólny dziennik zdarzeń (`ISimulationEventLog`) ze znacznikami czasu stanowi jedyne źródło prawdy dla alarmów, raportu "Czarnej Skrzynki" i oceny bezpieczeństwa A–F.

### D5. Command Lifecycle (Pause-Friendly Undo)
* **Decision:** While paused (planning mode), operator commands are appended to a pending list inside `CommandQueue` and are **not** executed yet. On resume or when clicking **Commit Action**, pending commands execute in FIFO order and each is stamped with the current simulation time (`simTimeSeconds`). `Undo` operates exclusively on pending commands (`UndoLastPending()`). When the simulation is running, commands execute immediately and are logged without `Undo`. `CommandQueue` exposes `Enqueue(cmd)`, `CommitPending(simTimeSeconds)`, and `UndoLastPending()`, stores `pendingCommands : List<IControlCommand>` and `executedHistory : List<CommandLogEntry>`, and exposes both as `IReadOnlyList<T>`.
* **In plain words:** While the simulation is paused, you are planning and can still take back your last planned change. Once you resume or commit, actions take effect for real and cannot be undone.
* **Why:** Matches the intended "Undo before committing" workflow and avoids the complex, error-prone problem of reversing physics that has already executed.
* **Consequence for code:** `Undo()` on individual `IControlCommand` objects only needs to revert an unapplied/queued value (or discard a pending adjustment), keeping command implementations small and easy to test.
* **PL:** W pauzie polecenia trafiają na listę oczekujących i można je cofać; po wznowieniu lub zatwierdzeniu wykonują się natychmiast ze znacznikiem czasu i trafiają do nieodwracalnej historii.

### D6. Fixed Simulation Step Order and Deferred State Change
* **Decision:** Simulation advances through `Step(fixedDtSeconds)` in a strict, fixed 10-stage sequence:
  1. Apply committed operator commands.
  2. `IShipController` decides actions (AI, when enabled in Phase 2).
  3. Reactor physics update via the active `IReactorState` (after applying any `pendingState`).
  4. Primary/secondary coolant loops and steam generator heat transfer.
  5. Turbine, condenser, and generator produce electrical power (`MWe`).
  6. `ShipPowerGrid` allocates electrical power via the **Composite** hierarchy.
  7. Ship movement, ice resistance, and hull wear calculation.
  8. Sensors measure physical values and notify `ISensorObserver` subscribers.
  9. Any reactor state transition requested by observers or `ControlRoom` is queued as `pendingState` and applied at the **start** of the next step (before stage 3).
  10. Economy, contract progress, voyage outcome evaluation, and immutable `ShipTelemetryDto` snapshot generation.
* **In plain words:** Every simulation slice executes the exact same checklist in the exact same order. Switching the reactor mode never happens halfway through calculating physics for that slice.
* **Why:** Prevents mid-step state switches from accidentally skipping or double-counting physics within a single tick.
* **Consequence for code:** Calling `Reactor.SetState(newState)` from observers or `ControlRoom` stores `pendingState` only; `Reactor.ApplyPendingState()` swaps `currentState` at the start of the next step and records the transition in `ISimulationEventLog`.
* **PL:** Każdy krok symulacji ma stałą kolejność 10 etapów, a zmiana stanu reaktora żądana przez alarmy lub sterownię następuje dopiero na początku kolejnego kroku, aby uniknąć podwójnego lub pominiętego przeliczenia fizyki.

### D7. JSON Configuration and Save Versioning
* **Decision:** Physical constants and gameplay balance numbers live in `data/physics.json` (alongside `data/contracts.json`, `data/factions.json`, and `data/sectors.json`). On startup, JSON files are deserialized into immutable configuration records and injected into `BorealIceworks.Core`. `savegame.json` contains a top-level integer field `schemaVersion` (starting at `1`). Loading an unknown or unsupported `schemaVersion` returns a clear validation error instead of crashing.
* **In plain words:** Tuning numbers are stored in plain text files so they can be tweaked without recompiling the code. Save files also stamp their format version so outdated files fail politely instead of crashing the app.
* **Why:** Eliminates magic numbers in C# classes, makes live parameter tweaking easy to demonstrate during review, and keeps persistence maintainable as fields evolve.
* **Consequence for code:** `PhysicsConstants` in C# holds defaults and fallbacks only; core subsystems accept injected configuration records rather than hardcoding magic literals.
* **PL:** Stałe fizyczne i dane świata siedzą w plikach JSON (`data/physics.json` itd.), a zapis `savegame.json` ma pole `schemaVersion`, co usuwa magiczne liczby z kodu i chroni przed awarią przy starych zapisach.

### D8. Explicit Voyage End Conditions
* **Decision:** Define `VoyageOutcome { InProgress, Completed, FailedMeltdown, FailedHullLost, FailedDeadline }`:
  * `FailedMeltdown`: core temperature stays above the critical threshold for `N` consecutive simulation seconds (both threshold and `N` live in `data/physics.json`).
  * `FailedHullLost`: hull integrity reaches `0`.
  * `FailedDeadline`: elapsed simulation time exceeds the contract's `deadlineSeconds`.
  * `Completed`: active contract objective is satisfied before any failure condition triggers.
  `SimulationFacade` evaluates and exposes `VoyageOutcome` to drive `SummaryScreen` and fulfill the expected-results requirement in the course form.
* **In plain words:** The rules for winning or losing a voyage are spelled out explicitly in one place. Everyone knows the exact moment a run ends and why it ended.
* **Why:** Without explicit end states, there is no complete game loop and no deterministic trigger for the post-voyage Black Box debrief.
* **Consequence for code:** Stage 10 of `Step(fixedDtSeconds)` evaluates end conditions and freezes physics updates once `VoyageOutcome` leaves `InProgress`.
* **PL:** Wynik rejsu (`VoyageOutcome`) jednoznacznie określa sukces i trzy warunki porażki (stopienie rdzenia, utrata kadłuba, przekroczenie czasu kontraktu) i zasila ekran podsumowania.

### D9. Composite Pattern Added (9 Patterns Total)
* **Decision:** Formally include the **Composite** pattern in the ship electrical grid, bringing the total pattern count to **9**:
  * Component interface: `IPowerConsumer` with `double GetRequiredPowerMw();`, `double AllocatePowerMw(double availableMw);`, and `int Priority { get; }`.
  * Leaf consumers: `PropulsionMotor`, `AntiFreezeHeater` (in addition to its existing pipeline-warming relation), and `RadarSystem`.
  * Composite: `PowerSubsystemGroup`, holding private `List<IPowerConsumer>` exposed as `IReadOnlyList<IPowerConsumer>`, plus `Add`/`Remove` helpers.
  * Load shedding: when total demand exceeds available electrical `MWe`, `ShipPowerGrid` sheds load starting from the lowest `Priority` consumer upwards.
* **In plain words:** One single machine and a whole group of machines follow the exact same interface when asking for electricity. When power runs short, the grid cuts less important systems first.
* **Why:** Electrical trade-offs (heaters vs. propulsion vs. radar/sonar) form the central operational tension of the game, and Composite keeps power-distribution logic clean and extensible.
* **Consequence for code:** Documented in `docs/uml/05_power_grid_composite.puml`, `README.md`, `docs/game_design_document.md`, and `docs/tech_architecture_plan.md`.
* **PL:** Wzorzec Kompozyt (`IPowerConsumer` / `PowerSubsystemGroup`) pozwala jednolicie rozdzielać moc między pojedyncze urządzenia i grupy odbiorników, zrzucając najmniej priorytetowe obciążenia przy niedoborze prądu (łącznie 9 wzorców).

### D10. Declared Primary Pattern and Polymorphic Interfaces
* **Decision:** The primary design pattern presented for Stage 2/3 evaluation is **State (`IReactorState`)**. The three declared polymorphic interfaces for the course form are:
  * **`IReactorState`:** Concrete states (`ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, `ScramEmergencyState`) differ in their thermal physics equations and which operator controls are locked out (for example blocking secondary steam flow when frozen or blocking control-rod withdrawal during emergency shutdown).
  * **`IIceSectorData`:** `RealIceSector` returns exact measured ice thickness with zero error, whereas `RadarFogOfWarProxy` adds seeded radar uncertainty margins and conceals true terrain fidelity until scanned or explored.
  * **`IShipController`:** `ManualPlayerController` forwards committed player commands, whereas AI strategies (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy`, Phase 2) generate automated commands prioritizing either thermal safety margins or maximum transit speed.
* **In plain words:** When presenting the project for grading, we spotlight the State pattern as our main centerpiece and pick three interfaces where different classes genuinely behave differently behind the same method calls.
* **Why:** Gives the lecturer a clear focal point matching the real architecture, while keeping additional supporting interfaces (`ICoolingSystem`, `IIceTerrain`, `IEmergencyEvent`, `IPowerConsumer`, `IHull`) intact in the domain model.
* **Consequence for code:** These three interfaces are explicitly documented and covered with dedicated polymorphic xUnit tests.
* **PL:** Głównym wzorcem do obrony jest `State` (`IReactorState`), a trzema deklarowanymi interfejsami polimorficznymi są `IReactorState`, `IIceSectorData` i `IShipController`.

### D11. Mechanical Differences Between Factions
* **Decision:** Factions differ in gameplay rules, fuel chemistry, and risk profile—not just cosmetic titles:
  * **Oil Consortium:** `IcebreakingRouteContract`, high credit reward, tight `deadlineSeconds`, supplies `MOXFuel` (higher thermal power, greater `RadioactiveWaste` generation, faster xenon buildup).
  * **Transport League:** `ConvoyEscortContract`, medium reward, wake-refreezing constraint (Phase 2 implementation), supplies standard `UraniumFuel`.
  * **Polar Institute:** `StationPowerSupplyContract`, lower reward, generous `deadlineSeconds`, supplies low-enriched `UraniumFuel` with lower operational risk.
* **In plain words:** Each faction offers a different kind of mission and a different fuel trade-off, so picking a faction actually changes how you run the ship and reactor.
* **Why:** Gives the **Abstract Factory** pattern (`IFactionMissionFactory`) a concrete mechanical purpose rather than producing identical objects with different strings.
* **Consequence for code:** Recorded in `docs/game_design_document.md` and `docs/uml/04_world_factions_fleet.puml`, with faction balance parameters driven by `data/factions.json`.
* **PL:** Każda frakcja różni się mechaniką kontraktu, paliwem i profilem ryzyka (np. Konsorcjum Naftowe daje paliwo MOX i ciasny termin), co nadaje realny sens Fabryce Abstrakcyjnej.

### D12. Stage-3 MVP Scope Freeze
* **Decision:** Freeze the Stage-3 MVP scope to: **1 icebreaker ship, 1 nuclear reactor, manual player control, playable `IcebreakingRouteContract`, and a simplified Arctic grid map**. Defer the following features to **Phase 2** (not designed or implemented during Stage 3): AI captains, frazil ice condenser clogging, wake refreezing, port market/trading, polar overview minimap, and audio/sound effects.
* **In plain words:** We keep the first finished version small enough to polish and test thoroughly for grading, and park the big extras cleanly on a Phase 2 list.
* **Why:** Prevents scope creep before the university deadline while preserving architectural seams (`IShipController`, `IFactionMissionFactory`, `IPowerConsumer`, `WeatherState`) for later expansion.
* **Consequence for code:** Stage-3 code and tests focus strictly on MVP deliverables; Phase 2 items are marked explicitly in `README.md`, `docs/game_design_document.md`, `docs/ui_design_spec.md`, and UML notes.
* **PL:** Zakres MVP na Etap 3 zamrażamy do 1 statku, 1 reaktora, sterowania ręcznego, kontraktu przebijania szlaku i uproszczonej mapy; reszta trafia do Fazy 2.

---

## Naming Unification (Rename Table)

All legacy names discovered during documentation audit are mapped to their canonical names below.

| Legacy Name / Concept | Unified Canonical Name | Reason / Reference |
| :--- | :--- | :--- |
| `IcebreakerInc` | `BorealIceworks` | Final project and repository branding |
| `Turn`-based / `ExecuteTurn()` | Real-time fixed-step `Update(realDeltaSeconds)` / `Step(fixedDtSeconds)` | D1, D6 |
| `deadlineTurns` | `deadlineSeconds` | D2 (SI seconds) |
| `refreezeToleranceTurns` | `refreezeToleranceSeconds` | D2 (SI seconds) |
| `DecideTurnActions(ship, sector)` | `DecideActions(ship, sector, simTimeSeconds)` | D2, D6, UML alignment |
| `TurnCommandQueue` / `EnqueueAndExecute` | `CommandQueue` / `Enqueue(cmd)`, `CommitPending(simTimeSeconds)`, `UndoLastPending()` | D5 |
| `TelemetryDto` | `ShipTelemetryDto` (immutable record) | Unification across facade and UI |
| `GetSensorAccuracy` | `GetRadarPrecision` | Matches `IHull` and `RadarFogOfWarProxy` |
| `Update(deltaTime)` | `Update(realDeltaSeconds)` | Clarifies real frame time vs. fixed sim step (D1) |
| `waterReserveLiters` | `waterReserveKg` | D2 (SI mass in kg) |
| `windSpeedKnots` | `windSpeedMs` | D2 (SI speed in m/s) |
| `requiredDistanceKm` | `requiredDistanceMeters` | D2 (SI length in m) |
| `requiredEnergyMwh` | `requiredEnergyMj` | D2 (SI energy in MJ = MW × s) |
| `halfLifeYears` | `halfLifeSeconds` | D2 (SI time in s) |
| `IIceSectorData` methods | `GetEstimatedIceThickness()`, `GetUncertaintyMargin()`, `GetTerrain()` | Canonical UML contract |
| `ISensorObserver` method | `Update(Sensor sensor)` | Canonical UML contract |
| Public `List<T>` return types | `IReadOnlyList<T>` | Encapsulation rule |

---

## Complete Design Pattern Inventory (9 Patterns)

| # | Pattern | Primary Interface / Class | UML Diagram |
| :--- | :--- | :--- | :--- |
| 1 | **State** *(Primary)* | `IReactorState` | `02_reactor_and_state.puml` |
| 2 | **Observer** | `Sensor`, `ISensorObserver`, `AlarmSystem`, `BlackBoxLogger` | `02_reactor_and_state.puml` |
| 3 | **Facade** | `SimulationFacade` | `01_architecture_overview.puml` |
| 4 | **Command** | `IControlCommand`, `CommandQueue` | `03_ship_ice_emergencies.puml` |
| 5 | **Decorator** | `IHull`, `HullDecorator` | `03_ship_ice_emergencies.puml` |
| 6 | **Proxy** | `IIceSectorData`, `RadarFogOfWarProxy` | `03_ship_ice_emergencies.puml` |
| 7 | **Strategy** | `IShipController` | `04_world_factions_fleet.puml` |
| 8 | **Abstract Factory** | `IFactionMissionFactory` | `04_world_factions_fleet.puml` |
| 9 | **Composite** | `IPowerConsumer`, `PowerSubsystemGroup` | `05_power_grid_composite.puml` |
