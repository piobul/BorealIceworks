# Architecture Decisions Record (ADR) – Boreal Iceworks

This document records the core architectural and design decisions for **Boreal Iceworks** (*Keep the Core Cool. Keep the Route Open.*). Every decision includes a plain-language summary and a one-line Polish summary so the design can be defended directly during coursework reviews.

**Source-of-truth priority on documentation conflicts:**
1. PlantUML diagrams (`docs/uml/*.puml`)
2. English Markdown documentation (`README.md`, `docs/*.md`)
3. Legacy Polish architecture file (`docs/old/architektura_techniczna_projektu_icebreaker_inc.md`, marked superseded)

---

## Decisions

### D1. Fixed Physics Timestep with Accumulator
* **Decision:** `SimulationFacade.Update(realDeltaSeconds)` never feeds raw frame time directly into physics. It adds `realDeltaSeconds * speedMultiplier * GameSecondsPerRealSecond` to an internal accumulator (`accumulatorSeconds`) and runs physics in constant increments of `FixedStepSeconds` (default: `1.0` simulation second) while `accumulatorSeconds >= FixedStepSeconds`. Processing per frame is capped at `MaxStepsPerUpdate` (default: `20`); if the cap is reached, excess accumulated time is discarded and a warning is recorded once per overflow episode in `ISimulationEventLog`. While paused, nothing is added to the accumulator.
* **In plain words:** Physics always moves forward in equal small slices, regardless of how fast or slow the computer renders frames. A sudden lag spike cannot destabilize or explode the reactor math.
* **Why:** Guarantees determinism, repeatability in automated tests (the same inputs always produce the same state), safe `1x` / `2x` / `3x` speed multipliers, and protection against large frame-time spikes.
* **Consequence for code:** Every physics method in `BorealIceworks.Core` accepts a fixed `dt` (`fixedDtSeconds`) or reads it from `ReactorContext` and never reads the system clock. `SimulationFacade.Step` is `internal` so the UI cannot bypass the accumulator.
* **PL:** Fizyka działa w stałych krokach czasu (akumulator z limitem kroków na klatkę), dzięki czemu lagi i zmiany prędkości symulacji nie psują obliczeń i testy są powtarzalne.

### D2. Time Scale and Coherent SI-Based Units
* **Decision:** Use coherent SI-based units (°C and MW accepted) across the domain model: simulation time in seconds (`s`), power in megawatts (`MW`, distinguishing thermal `MWt` and electrical `MWe`), temperature in degrees Celsius (`°C`), length in meters (`m`), mass in kilograms (`kg`), and energy in megajoules (`MJ`). Every physical field and property carries a unit suffix (for example `CoreTemperatureC`, `ThermalPowerMw`, `ThicknessMeters`, `MassKg`, `WaterReserveKg`, `WindSpeedMs`, `HalfLifeSeconds`). `GameSecondsPerRealSecond` is a JSON parameter enabling modes (default `60`, tutorial e.g. `120`). Balance guideline: pipeline freezing time in `physics.json` is on the order of 30–60 simulation minutes so that `1x` leaves the player several seconds of real time to react. All contract deadlines are stored in simulation seconds (`deadlineSeconds`).
* **In plain words:** The whole codebase shares one coherent measurement system and one configurable clock speed. Everyone immediately knows whether a number means meters, kilograms, seconds, °C, or megawatts.
* **Why:** Xenon poisoning unfolds over hours while pipe freezing can happen in minutes; without a shared time scale and consistent units, gameplay parameters cannot be balanced reliably.
* **Consequence for code:** Legacy step-based deadlines, kilometers, liters, knots, and megawatt-hours in the domain layer are converted to coherent SI-based suffixes (`deadlineSeconds`, `requiredDistanceMeters`, `waterReserveKg`, `windSpeedMs`, `requiredEnergyMj`).
* **PL:** W całej symulacji używamy spójnych jednostek opartych na SI (°C i MW akceptowane) z przyrostkiem w nazwie pola oraz jednej konfigurowalnej skali czasu (domyślnie `GameSecondsPerRealSecond = 60`, np. `120` w samouczku), co ułatwia balans fizyki i eliminuje pomyłki jednostek.

### D3. Injected Random Source
* **Decision:** Introduce `IRandomSource` with `double NextDouble();` and a concrete implementation `SeededRandomSource(int seed)` (plus overload `SeededRandomSource(int seed, long drawCount)` and `DrawCount : long` for save/load position restoration), injected through constructors. `BorealIceworks.Core` never calls `new Random()` or `Random.Shared`. Randomness for radar measurement noise, emergency generation, and weather variation flows exclusively through this interface.
* **In plain words:** All "luck" in the simulation comes from a single object initialized with a known starting seed. Given the same seed (and draw position after loading a save), the exact same sequence of random events happens again.
* **Why:** Makes unit tests deterministic and repeatable, enables save/load to preserve future outcomes, and makes voyage replays possible.
* **Consequence for code:** `RadarFogOfWarProxy`, emergency event generation, and `WeatherState` accept `IRandomSource` in their constructors. Per D16, `RadarFogOfWarProxy` samples noise once at scan/exploration and caches it so getters and UI rendering never advance the random stream.
* **PL:** Cała losowość trafia przez wstrzykiwany interfejs `IRandomSource` z ziarnem i licznikiem losowań (`DrawCount`), dzięki czemu testy są powtarzalne, a zapis/odczyt gry odtwarza tę samą przyszłość.

### D4. Single Domain Event Log
* **Decision:** Introduce `ISimulationEventLog` with `Record(SimulationEvent e)` and `IReadOnlyList<SimulationEvent> Events`. `SimulationEvent` is an immutable record containing `(SimTimeSeconds, Category, Severity, Message)` where `Category` and `Severity` are enums: `EventCategory { Alarm, Command, Emergency, StateChange, Navigation, System }` and `EventSeverity { Info, Warning, Critical }`. The **Observer** pattern remains in place: both `AlarmSystem` and `BlackBoxLogger` implement `ISensorObserver` and write edge-triggered threshold events to `ISimulationEventLog` (recording when a threshold is entered and when it clears, not every step). The accumulator-overflow warning is recorded once per overflow episode, not once per frame. `CommandQueue`, emergency events, and reactor state transitions also record entries in this same log.
* **In plain words:** Everything important gets written into one shared notebook with an exact timestamp and clear category/severity labels. Alarms log when trouble starts and when it clears instead of spamming every tick.
* **Why:** Eliminates duplicate, drifting event histories, prevents log flooding during sustained alarms or lag spikes, and establishes a single source of truth for the alarm HUD, the Black Box report, and the `A`–`F` safety rating.
* **Consequence for code:** The voyage safety rating (`A`–`F`) is computed directly from `ISimulationEventLog` rather than from separate ad-hoc counters.
* **PL:** Jeden wspólny dziennik zdarzeń (`ISimulationEventLog`) z enumami kategorii i wagi stanowi jedyne źródło prawdy; alarmy i przepełnienia akumulatora logują się tylko przy zmianie stanu (na zboczu), a nie co klatkę.

### D5. Command Lifecycle Without Undo-on-Execute (Real-Time Model)
* **Decision:** `IControlCommand` exposes only `Execute()` and `GetDescription()`; already-executed physics cannot be undone. `CommandQueue` contract: `Enqueue(cmd)` (adds to pending), `EnqueueImmediate(cmd)` (writes directly to committed buffer without touching pending; ignores a `TriggerScramCommand` when an identical SCRAM already waits in `committedCommands` to prevent duplicate entries and log spam), `UndoLastPending()` (removes last pending, only while paused/planning), `CommitPending()` (moves pending to the committed buffer), `DrainCommitted() : IReadOnlyList<IControlCommand>` (returns and clears the buffer), and `GetPendingCommands() : IReadOnlyList<IControlCommand>`. Command history lives exclusively in `ISimulationEventLog` (category `EventCategory.Command`). Paused = planning: new commands go to pending and nothing executes. Running: `SimulationFacade.QueueCommand` calls `Enqueue` + `CommitPending` immediately. Commit/Resume moves all pending to committed. Commands are executed only in `Step` stage 1, stamped with that step's simulation time, and logged to `ISimulationEventLog`. UI sliders create ONE command on mouse release (no command per frame) and display planned values while planning via `SimulationFacade.GetPlannedValues()`.
* **In plain words:** You plan in pause (and can drop the last plan), commit, and the ship carries out everything at the next tick. Operator SCRAM bypasses planning via `EnqueueImmediate` (ignoring duplicate queued SCRAMs) and can never be undone. Undo of already executed physics does not exist.
* **Why:** Keeps the real-time simulation honest, removes fragile reverse-physics state from commands, and keeps a single command history inside `ISimulationEventLog`.
* **Consequence for code:** Concrete command classes (`AdjustControlRodsCommand`, `SetPumpFlowCommand`, `ToggleAntiFreezeHeaterCommand`, `SetTargetSpeedCommand`, `TriggerSonarScanCommand`, `TriggerScramCommand`) store only target parameters (or target reactor reference) and execute only during `Step` stage 1. `TriggerScramCommand` has an `internal` constructor so only `SimulationFacade.TriggerScram()` can create it (the UI cannot plan or undo it). `EnqueueImmediate` is used by `SimulationFacade.TriggerScram()` so SCRAM bypasses planning without committing other planned commands, and ignores a `TriggerScramCommand` when an identical SCRAM already waits in `committedCommands`.
* **PL:** W pauzie planujesz polecenia (można cofnąć ostatnie z listy oczekujących), a po zatwierdzeniu lub w trybie bieżącym statek wykonuje je w etapie 1 kroku `Step` i zapisuje w `ISimulationEventLog`; `EnqueueImmediate` (dla `TriggerScramCommand` z konstruktorem `internal`) omija planowanie, deduplikuje powtórny SCRAM w buforze zatwierdzonych komend i nie pozwala cofnąć wykonanej fizyki.

### D6. Fixed Simulation Step Order (Stages 0–7) and Deferred State Change
* **Decision:** Simulation advances through `Step(fixedDtSeconds)` in a strict, fixed 8-stage sequence (stages 0–7):
  0. `Reactor.ApplyPendingState()` — applies `pendingState` collected during the previous step (requests from sensors, `ControlRoom`, and states) so interlocks of a newly entered state apply to the commands of this step.
  1. `IShipController.DecideActions(...)` supplies commands (`ManualPlayerController` returns `CommandQueue.DrainCommitted()`); commands execute, `TriggerScramCommand` switches to `ScramEmergencyState` immediately and clears `pendingState`, and executed actions are stamped and logged to `ISimulationEventLog`.
  2. Emergencies: roll new events (via `IRandomSource`), `Tick(fixedDtSeconds)` active ones, and resolve via `RepairTeam`.
  3. `ReactorPlant.Step(fixedDtSeconds)`: reactor physics via `IReactorState` (states may call `Reactor.SetState` to request a deferred transition), primary/secondary loops, steam generator, turbine/condenser/generator.
  4. `ShipPowerGrid` allocation via **Composite** (executed inside `ReactorPlant`).
  5. Navigation and hull wear (uses the `RealIceSector`, see D16).
  6. Sensors measure and notify `ISensorObserver` subscribers; sensors/`ControlRoom` call `Reactor.SetState` to request a deferred transition for stage 0 of the next step.
  7. Economy, contract progress, `VoyageOutcome` evaluation (via `VoyageOutcomeEvaluator`), and immutable `ShipTelemetryDto` snapshot generation.
* **In plain words:** Every simulation slice executes the exact same 8-step checklist in the exact same order. Pending sensor/state requests from the previous tick apply at stage 0 so their interlocks govern stage 1 commands, while an operator SCRAM in stage 1 takes effect immediately before stage 3 physics.
* **Why:** Prevents mid-step state switches from skipping or double-counting physics, keeps sensor requests from overriding an immediate operator SCRAM, and ensures interlocks apply consistently.
* **Consequence for code:** See D20 for the complete `SetState`, `ApplyPendingState`, and `TriggerScram` contract.
* **PL:** Każdy krok symulacji ma stałą kolejność 8 etapów (0–7): w etapie 0 stosowany jest `pendingState` z poprzedniego kroku, w etapie 1 wykonują się komendy (gdzie `TriggerScramCommand` działa od razu i czyści `pendingState`), w etapach 3 i 6 można składać żądania `SetState`, a w etapie 7 oceniany jest wynik rejsu.

### D7. JSON Configuration and Save Versioning
* **Decision:** Physical constants and gameplay balance numbers live in `data/physics.json` (alongside `data/contracts.json`, `data/factions.json`, and `data/sectors.json`). On startup, JSON files are deserialized into immutable configuration records and injected into `BorealIceworks.Core`. `data/physics.json` includes the state-hysteresis thresholds named in D20 (`ScramRecoveryTemperatureC`, `StartupPowerThresholdMw`, `ShutdownPowerThresholdMw`, `OverheatClearTemperatureC`, `FrozenThawTemperatureC`, with `StartupPowerThresholdMw > ShutdownPowerThresholdMw`). `savegame.json` contains a top-level integer field `schemaVersion` (starting at `1`), plus `seed`, `drawCount`, `accumulatorSeconds`, simulation time, `currentState` name, and `pendingState` name (D16, D20). It stores NO command lists; pending (planned) commands are not persisted, and `SaveGame` is rejected with a clear error when the committed-command buffer is not empty. Loading an unknown or unsupported `schemaVersion` returns a clear validation error instead of crashing.
* **In plain words:** Tuning numbers are stored in plain text files so they can be tweaked without recompiling the code. Save files also stamp their format version, RNG state, and reactor state names (with no command lists) so outdated files or saves attempted with a non-empty committed buffer fail politely instead of crashing.
* **Why:** Eliminates magic numbers in C# classes, makes live parameter tweaking easy to demonstrate during review, and keeps persistence maintainable as fields evolve.
* **Consequence for code:** `PhysicsConstants` in C# holds defaults and fallbacks only; core subsystems accept injected configuration records rather than hardcoding magic literals.
* **PL:** Stałe fizyczne (w tym progi histerezy z D20) i dane świata siedzą w plikach JSON (`data/physics.json` itd.), a zapis `savegame.json` ma pole `schemaVersion`, nazwy `currentState` i `pendingState` oraz stan RNG (bez list komend; planowane komendy nie są zapisywane, a `SaveGame` jest odrzucany z czytelnym błędem, gdy bufor zatwierdzonych komend nie jest pusty).

### D8. Explicit Voyage End Conditions
* **Decision:** Define `VoyageOutcome { InProgress, Completed, FailedMeltdown, FailedHullLost, FailedDeadline }`:
  * `FailedMeltdown`: core temperature stays above the critical threshold for `N` consecutive simulation seconds (both threshold and `N` live in `data/physics.json`). The consecutive-seconds counter lives in `VoyageOutcomeEvaluator` (called from stage 7), not in the facade.
  * `FailedHullLost`: hull integrity ratio reaches `0`.
  * `FailedDeadline`: `Contract.IsFailed(progress)` returns `true` (mapped by the facade to `FailedDeadline`).
  * `Completed`: active contract objective (`Contract.IsCompleted(progress)`) is satisfied before any failure condition triggers.
  `SimulationFacade` exposes `VoyageOutcome` to drive `SummaryScreen`.
* **In plain words:** The rules for winning or losing a voyage are spelled out explicitly in one dedicated evaluator. Everyone knows the exact moment a run ends and why it ended.
* **Why:** Without explicit end states, there is no complete game loop and no deterministic trigger for the post-voyage Black Box debrief.
* **Consequence for code:** Stage 7 of `Step(fixedDtSeconds)` calls `VoyageOutcomeEvaluator` and freezes physics updates once `VoyageOutcome` leaves `InProgress`.
* **PL:** Wynik rejsu (`VoyageOutcome`) jednoznacznie określa sukces i trzy warunki porażki (stopienie rdzenia, utrata kadłuba, przekroczenie czasu kontraktu) obliczane w `VoyageOutcomeEvaluator` w etapie 7.

### D9. Composite Pattern Added (9 Patterns Total) and Leaf-Level Shedding
* **Decision:** Formally include the **Composite** pattern in the ship electrical grid, bringing the total pattern count to **9**:
  * Component interface: `IPowerConsumer` with `double GetRequiredPowerMw();`, `double AllocatePowerMw(double availableMw);`, and `int Priority { get; }`.
  * Leaf consumers: `PropulsionMotor`, `AntiFreezeHeater` (in addition to its existing pipeline-warming relation, with warming effectiveness proportional to `allocatedPowerMw / requiredPowerMw`), and `RadarSystem`.
  * Composite: `PowerSubsystemGroup`, holding private `List<IPowerConsumer>` exposed as `IReadOnlyList<IPowerConsumer>`, plus `Add`/`Remove` helpers.
  * Shedding rule: `ShipPowerGrid` flattens the tree to leaf consumers and sheds from the lowest **leaf** `Priority` upwards. A `PowerSubsystemGroup` only sums demand and provides structure; its own `Priority` is not used for shedding. `AllocatePower(availableMw)` is the single input (no redundant `totalAvailableMw` field).
* **In plain words:** Single machines and groups share the same interface when reporting demand. When electricity runs short, the grid looks inside the groups and cuts the least important individual devices first.
* **Why:** Electrical trade-offs (heaters vs. propulsion vs. radar/sonar) form the central operational tension of the game, and leaf-level shedding guarantees predictable priority behavior.
* **Consequence for code:** Documented in `docs/uml/05_power_grid_composite.puml`, `README.md`, `docs/game_design_document.md`, and `docs/tech_architecture_plan.md`.
* **PL:** Wzorzec Kompozyt (`IPowerConsumer` / `PowerSubsystemGroup`) grupuje odbiorniki, ale przy niedoborze mocy `ShipPowerGrid` spłaszcza drzewo do liści i zrzuca obciążenia od najniższego priorytetu liścia (łącznie 9 wzorców).

### D10. Declared Primary Pattern and Polymorphic Interfaces
* **Decision:** The primary design pattern presented for Stage 2/3 evaluation is **State (`IReactorState`)**. The three declared polymorphic interfaces for the course form are:
  * **`IReactorState`:** Concrete states (`ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, `ScramEmergencyState`) differ in their thermal physics equations, `SafetyPriority`, `AcceptsTransitionTo(target)`, and which operator controls are locked out (for example blocking secondary steam flow when frozen or blocking control-rod withdrawal during emergency shutdown).
  * **`IIceSectorData`:** `RealIceSector` returns exact measured ice thickness with zero error, whereas `RadarFogOfWarProxy` returns cached radar uncertainty margins sampled once at scan/exploration and conceals true terrain behind `UnknownIceTerrain` until explored.
  * **`IShipController`:** `ManualPlayerController` forwards committed player commands from `CommandQueue.DrainCommitted()` (no internal queue), whereas AI strategies (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy`, Phase 2) generate automated commands prioritizing either thermal safety margins or maximum transit speed. Phase 2 also narrows `IShipController.DecideActions` parameter from `IcebreakerShip` to a read-only ship view.
* **In plain words:** When presenting the project for grading, we spotlight the State pattern as our main centerpiece and pick three interfaces where different classes genuinely behave differently behind the same method calls.
* **Why:** Gives the lecturer a clear focal point matching the real architecture, while keeping additional supporting interfaces (`ICoolingSystem`, `IIceTerrain`, `IEmergencyEvent`, `IPowerConsumer`, `IHull`) intact in the domain model.
* **Consequence for code:** These three interfaces are explicitly documented and covered with dedicated polymorphic xUnit tests.
* **PL:** Głównym wzorcem do obrony jest `State` (`IReactorState`), a trzema deklarowanymi interfejsami polimorficznymi są `IReactorState`, `IIceSectorData` i `IShipController`.

### D11. Mechanical Differences Between Factions
* **Decision:** Factions differ in gameplay rules, fuel chemistry, and risk profile—not just cosmetic titles:
  * **Oil Consortium (MVP playable):** `IcebreakingRouteContract`, high credit reward, tight `deadlineSeconds`, supplies `MOXFuel` (higher thermal power, greater `RadioactiveWaste` generation, faster xenon buildup).
  * **Polar Institute (MVP playable):** second variant of `IcebreakingRouteContract` (lower reward, longer `deadlineSeconds`, lower risk), supplies low-enriched `UraniumFuel`. `StationPowerSupplyContract` (ship arrives, stays N hours, returns to port) stays Phase 2.
  * **Transport League *(Phase 2)*:** `ConvoyEscortContract`, medium reward, wake-refreezing constraint, supplies standard `UraniumFuel`.
* **In plain words:** Each faction offers a different kind of mission and a different fuel trade-off, so picking a faction actually changes how you run the ship and reactor. Oil Consortium and Polar Institute are playable in Stage-3 MVP.
* **Why:** Gives the **Abstract Factory** pattern (`IFactionMissionFactory`) a concrete mechanical purpose rather than producing identical objects with different strings.
* **Consequence for code:** Recorded in `docs/game_design_document.md` and `docs/uml/04_world_factions_fleet.puml`, with faction balance parameters driven by `data/factions.json`.
* **PL:** Każda frakcja różni się mechaniką kontraktu, paliwem i profilem ryzyka; w MVP grywalne są Konsorcjum Naftowe (`MOXFuel`) i Instytut Polarny (`UraniumFuel`), a Liga Transportowa jest zablokowana na Fazę 2.

### D12. Stage-3 MVP Scope Freeze
* **Decision:** Freeze the Stage-3 MVP scope to: **1 icebreaker ship, 1 nuclear reactor (`ReactorPlant`), manual player control, playable `IcebreakingRouteContract` (*Oil Consortium* with `MOXFuel` and *Polar Institute* with low-enriched `UraniumFuel`), predefined `Route` with speed/sonar/SCRAM commands, MVP emergencies (`FrozenValvesEvent`, `SensorMalfunctionEvent`), pre-voyage Loadout screen, and a simplified Arctic grid map**. Defer the following features to **Phase 2**: AI captains and hiring (`HiredCaptain`/`Company.captains`), narrowing `IShipController.DecideActions` parameter from `IcebreakerShip` to a read-only ship view, frazil ice condenser clogging, wake refreezing (`WeatherState.GetWakeRefreezeRate()`), hull icing (no model exists), waypoint drawing, `ConvoyEscortContract`, `StationPowerSupplyContract`, `SecondaryLoopLeak`, port market/trading, `Fleet Archive`, polar overview minimap, and audio/sound effects.
* **In plain words:** We keep the first finished version small enough to polish and test thoroughly for grading, and park the big extras cleanly on a Phase 2 list.
* **Why:** Prevents scope creep before the university deadline while preserving architectural seams (`IShipController`, `IFactionMissionFactory`, `IPowerConsumer`, `WeatherState`, `Route`) for later expansion.
* **Consequence for code:** Stage-3 code and tests focus strictly on MVP deliverables; Phase 2 items are marked explicitly in `README.md`, `docs/game_design_document.md`, `docs/ui_design_spec.md`, and UML notes.
* **PL:** Zakres MVP na Etap 3 zamrażamy do 1 statku, 1 reaktora (`ReactorPlant`), sterowania ręcznego, wariantów kontraktu przebijania szlaku i uproszczonej mapy; pozostałe funkcje (w tym zawężenie `IShipController.DecideActions`) trafiają do Fazy 2.

### D13. `ReactorPlant` Aggregate ("Engine Room")
* **Decision:** Introduce `ReactorPlant` as the aggregate owning `Reactor`, `PrimaryLoop`, `SteamGenerator`, `SecondaryLoop`, `Turbine`, `Condenser`, `Generator`, `ShipPowerGrid`, `EmergencyCoolingSystem`, and `AntiFreezeHeater` (as a leaf registered in the grid tree). `ReactorPlant.Step(fixedDtSeconds)` executes D6 stages 3–4 in order; inside `ReactorPlant.Step`, cooling loops and `ReactorContext.HeatRemovedMw` use temperatures from the end of the previous step (one-step lag, explicit Euler). `IcebreakerShip` is composed of `ReactorPlant`, `ControlRoom`, and `NavigationState`, and holds `IHull`, `IShipController`, and `RepairTeam`s. `Reactor` is no longer a direct member of `IcebreakerShip`. `ControlRoom` has a relation to `Reactor` so it can request state changes via `SetState`, which only stores `pendingState`. Supporting records/enums added to UML: `ReactorContext` (`FixedDtSeconds`, `AmbientTemperatureC`, `HeatRemovedMw`), `VoyageProgress` (`SimTimeSeconds`, `DistanceCoveredMeters`), `PowerDistribution` (per consumer: name, required MW, allocated MW), `FactionType`, and `ModeratorType`. Every physics method either receives `fixedDtSeconds` directly or reads it from `ReactorContext`.
* **In plain words:** The ship is the car, `ReactorPlant` is the engine; the ship does not hold every pipe directly.
* **Why:** Reduces coupling on `IcebreakerShip`, makes the thermodynamic/power-generation pipeline explicit and testable in isolation, and aligns `ControlRoom` with deferred state transitions.
* **Consequence for code:** `docs/uml/01_architecture_overview.puml` and `docs/uml/02_reactor_and_state.puml` model `ReactorPlant` and the supporting records/enums.
* **PL:** `ReactorPlant` grupuje cały układ napędowo-reaktorowy (jak silnik w aucie), a `IcebreakerShip` składa się z `ReactorPlant`, `ControlRoom` i `NavigationState`.

### D14. Navigation in MVP
* **Decision:** Add `Route` (ordered `IReadOnlyList` of sector coordinates, predefined per contract) and `NavigationState` (`PositionAlongRouteMeters`, `CurrentSpeedMs`, `TargetSpeedMs`). Add commands `SetTargetSpeedCommand` and `TriggerSonarScanCommand` (replacing direct external calls to `ArcticMap.TriggerActiveSonarScan`). Stage-3 minimum: predefined route where the player controls target speed and sonar scans. Player-drawn waypoints are Phase 2 and populate the same `Route` list without redesign. `StationPowerSupplyContract` (ship arrives, stays N hours, returns to port) is Phase 2.
* **In plain words:** In the MVP, the route is pre-plotted on the chart; you control how fast you push through the ice and when to ping the sonar. Drawing custom routes comes later without changing the data structure.
* **Why:** Delivers a playable navigation loop in Stage 3 without getting bogged down in pathfinding UI before core reactor/ice mechanics are proven.
* **Consequence for code:** Navigation state and speed/sonar commands are modeled in `01_architecture_overview.puml` and `03_ship_ice_emergencies.puml`.
* **PL:** W MVP trasa (`Route`) jest z góry określona dla kontraktu, a gracz steruje prędkością docelową i skanami sonaru przez komendy; rysowanie własnych waypointów trafia do Fazy 2.

### D15. Emergencies in MVP
* **Decision:** `IEmergencyEvent` gains `Tick(fixedDtSeconds: double) : void` and `IsResolved : bool` so ongoing effects can escalate over time. MVP implementations are `FrozenValvesEvent` and `SensorMalfunctionEvent`. `SecondaryLoopLeak` is deferred to Phase 2. `RepairTeam` stays in MVP to resolve active emergencies during `Step` stage 2.
* **In plain words:** Active emergencies tick forward every step and can worsen until you assign a repair crew to fix them. Two clear emergency types ship in the MVP.
* **Why:** Gives the crew management strip a real purpose while keeping the emergency roster manageable for Stage 3.
* **Consequence for code:** Updated in `docs/uml/03_ship_ice_emergencies.puml` and added as a dedicated section in `docs/game_design_document.md`.
* **PL:** Awarie (`IEmergencyEvent`) mają metodę `Tick(fixedDtSeconds)` i flagę `IsResolved`; w MVP występują `FrozenValvesEvent` i `SensorMalfunctionEvent` naprawiane przez `RepairTeam`.

### D16. Fog of War Without Breaking Determinism
* **Decision:** `RadarFogOfWarProxy` samples measurement noise ONCE (at scan or exploration) and caches it. Its getters are pure and never call `IRandomSource`, ensuring UI rendering never advances the random stream. Truth vs. view: `ArcticMap.GetSectorAt(col, row) : IIceSectorData` returns the proxy (for UI and AI). A separate internal `GetRealSectorAt(col, row) : RealIceSector` is used exclusively by `Step` stage 5 (`IcebreakerShip.StepSimulation` takes `RealIceSector`). `RadarFogOfWarProxy.GetTerrain()` returns the real terrain only after exploration; before that it returns `UnknownIceTerrain` (a null-object implementing `IIceTerrain` with conservative values). Radar precision is read per query from the ship's `IHull.GetRadarPrecision()` instead of a stale cached field.
* **In plain words:** Reading the map never rolls dice behind your back. The ship's hull actually breaks the real ice underneath, while the radar screen only shows your cached scan estimate until you explore or ping again.
* **Why:** Prevents UI frame rate from mutating simulation RNG state and stops physics from accidentally using noisy radar estimates as ground truth.
* **Consequence for code:** `SeededRandomSource` exposes `DrawCount : long` and constructor `(seed, drawCount)`. `savegame.json` stores `schemaVersion`, `seed`, `drawCount`, `accumulatorSeconds`, simulation time, `currentState` name, and `pendingState` name (no command lists; pending commands are not persisted, and `SaveGame` is rejected with a clear error when the committed-command buffer is not empty).
* **PL:** `RadarFogOfWarProxy` losuje szum tylko raz (przy skanie/eksploracji) i zwraca `UnknownIceTerrain` przed odkryciem; fizyka etapu 5 zawsze używa `RealIceSector`.

### D17. Facade API, DTOs, and Hull Contracts
* **Decision:** `SimulationFacade` public API includes: `SetPaused(bool)`, `IsPaused`, `SetSpeedMultiplier(int)`, `TriggerScram()`, `QueueCommand(IControlCommand)`, `CommitPendingCommands()`, `UndoLastPendingCommand()`, `GetEvents() : IReadOnlyList<SimulationEvent>`, `GetSectorIntel(col, row) : SectorIntelDto`, `GetWeatherSnapshot() : WeatherDto`, `GetContractSnapshot() : ContractDto`, `GetPlannedValues() : PlannedControlsDto`, `GetTelemetrySnapshot() : ShipTelemetryDto`, `GetVoyageOutcome() : VoyageOutcome`, `SaveGame(string)`, and `LoadGame(string)`. All DTOs are immutable records. `Step` becomes `internal` so the UI cannot bypass the accumulator. `ShipTelemetryDto` covers everything the UI displays: sim time, core temperature, pressure, thermal/electrical power, turbine RPM, steam output, xenon ratio, waste amount, reactor state name, `ScramQueued` (`bool`, true when a SCRAM waits in `committedCommands` while paused), hull integrity ratio, per-consumer power allocation (`PowerDistribution`), current/target speed, position along route, remaining `deadlineSeconds`, and `VoyageOutcome`. Contract deadline is owned by `Contract.IsFailed(progress)`; the facade maps it to `FailedDeadline`. The consecutive-seconds-over-critical-temp counter lives in `VoyageOutcomeEvaluator` (stage 7). `IHull` adds `GetIntegrityRatio()` and `GetArmorRatio()` (0..1); `HullDecorator` base members become `virtual` and delegate to `wrappedHull` (not `{abstract}`); `IcebreakerShip.UpgradeHull` takes `Func<IHull, HullDecorator>` instead of a prebuilt decorator. Normalized ranges `0..1` apply to `wear`, `integrity`, `precision`, and `thermalInsulation`; `radarPrecision` is expressed in meters (1-sigma).
* **In plain words:** The UI talks to one clean, complete facade and only receives read-only snapshots. Hull upgrades wrap cleanly like nested Russian dolls without boilerplate overrides.
* **Why:** Eliminates missing telemetry fields, protects the fixed-timestep accumulator from direct `Step` calls, and keeps `VoyageOutcome` logic out of the facade.
* **Consequence for code:** Reflected in `docs/uml/01_architecture_overview.puml`, `docs/uml/03_ship_ice_emergencies.puml`, `README.md`, and `docs/tech_architecture_plan.md`.
* **PL:** `SimulationFacade` udostępnia kompletny zestaw metod (w tym `TriggerScram()`) i niemutowalnych DTO (w tym `ScramQueued`; `Step` jest `internal`), `VoyageOutcomeEvaluator` pilnuje warunku stopienia rdzenia, a `HullDecorator` deleguje metody bazowe przez `virtual`.

### D18. Pre-Voyage Loadout Screen (MVP)
* **Decision:** `PortScreen` is replaced in MVP by a simple pre-voyage Loadout screen: pick faction/contract (playable factions are `OilConsortiumFactory` with `MOXFuel` and `PolarInstituteFactory` with low-enriched `UraniumFuel`; `TransportLeagueFactory` is shown as locked / Phase 2) and hull upgrades (`HullDecorator`). No market and no hiring. `Fleet Archive` and `HiredCaptain`/`Company.captains` are Phase 2.
* **In plain words:** Before departing, you simply pick your available contract and bolt on hull upgrades—no full port economy or crew market in the MVP.
* **Why:** Matches the Stage-3 MVP freeze (D12) while keeping the upgrade loop playable from launch.
* **Consequence for code:** Updated in `docs/ui_design_spec.md`, `README.md`, and `docs/uml/04_world_factions_fleet.puml`.
* **PL:** Zamiast pełnego ekranu portu w MVP jest prosty ekran wyposażenia (`Loadout`): wybór kontraktu (grywalne Konsorcjum Naftowe i Instytut Polarny) i ulepszeń kadłuba (`Decorator`), bez rynku i rekrutacji.

### D19. Tooling: `.NET 11.0` and `.slnx`
* **Decision:** Set `TargetFramework` to `net11.0` for all projects (shared in `Directory.Build.props` alongside `Nullable` and `ImplicitUsings`) and use `BorealIceworks.slnx` as the solution file.
* **In plain words:** Every project targets the newest .NET SDK (`11.0`) via one shared config file, using the `.slnx` solution format.
* **Why:** Newest release; no course requirement specifies a specific .NET version. Revisit only if the lecturer's environment requires otherwise.
* **Consequence for code:** Requires .NET SDK 11.0 or later. Changing the target framework later is a single edit in `Directory.Build.props`.
* **PL:** Wszystkie projekty używają `net11.0` (wspólny plik `Directory.Build.props` z `Nullable` i `ImplicitUsings`) oraz rozwiązania `BorealIceworks.slnx`. Wymagany jest .NET SDK 11.0+; zmianę wersji rozważamy tylko wtedy, gdy wymusi ją środowisko prowadzącego.

### D20. Unified Reactor State Transitions and SCRAM
* **Decision:** Unify reactor state transitions and SCRAM under one mechanism with two entry paths: (1) deferred request path `Reactor.SetState(target: IReactorState) : bool` used by sensors/`ControlRoom` (stage 6) and states in `UpdatePhysics` (stage 3), applied at stage 0 of the next step; and (2) immediate operator SCRAM path via `TriggerScramCommand` (`Execute()` calls `Reactor.TriggerScram()`), executed in stage 1 before stage 3 physics and bypassing planning via `CommandQueue.EnqueueImmediate(cmd)`. `IReactorState` adds `SafetyPriority : int` and `AcceptsTransitionTo(target: IReactorState) : bool`; `Reactor` has no `if`/`switch` on state type/name and resolves saved `currentState` and `pendingState` names via an injected `IReadOnlyDictionary<string, IReactorState>`.
* **In plain words:** Automated sensor and state requests wait in line until the start of the next tick so their safety locks apply before commands run, while pressing SCRAM always jumps straight to the front of the committed queue and trips the reactor immediately—even during pause.
* **Why:** Closes every gap between deferred sensor transitions, immediate operator SCRAM, command-queue planning, hysteresis exits, save/load restoration, and log spam prevention.
* **Consequence for code:**

  **`SafetyPriority` & Allowed Transitions Table**

  | Current State | `SafetyPriority` | Allowed Targets (`AcceptsTransitionTo`) | Exit / Recovery Condition (owned by state, thresholds in `data/physics.json`) |
  | :--- | :---: | :--- | :--- |
  | `ColdShutdownState` | `0` | `NormalOperationState`, `ScramEmergencyState` | Requests `NormalOperationState` when thermal power ≥ `StartupPowerThresholdMw` |
  | `NormalOperationState` | `1` | `OverheatingAlertState`, `FrozenLoopState`, `ColdShutdownState`, `ScramEmergencyState` | Requests `ColdShutdownState` when thermal power < `ShutdownPowerThresholdMw` and rods fully inserted (`StartupPowerThresholdMw` > `ShutdownPowerThresholdMw`) |
  | `FrozenLoopState` | `2` | `NormalOperationState`, `OverheatingAlertState`, `ScramEmergencyState` | Requests `NormalOperationState` when secondary loop temperature > `FrozenThawTemperatureC` |
  | `OverheatingAlertState` | `3` | `NormalOperationState`, `ScramEmergencyState` | Requests `NormalOperationState` when core temperature < `OverheatClearTemperatureC` |
  | `ScramEmergencyState` | `4` | `ColdShutdownState` only (plus no-op to itself) | Requests `ColdShutdownState` when core temperature < `ScramRecoveryTemperatureC` and all rods fully inserted; `UpdatePhysics` drives all rods to full insertion every tick (idempotent) |

  Every state accepts `ScramEmergencyState`; transitioning to the already active state is a no-op (no log). Entry into `OverheatingAlertState` or `FrozenLoopState` comes from sensors/`ControlRoom` thresholds in stage 6. Only applied transitions are logged (`EventCategory.StateChange`); rejected requests are not logged. `SetState` returns `false` without logging if rejected, otherwise stores `pendingState` only if empty or `target.SafetyPriority > pendingState.SafetyPriority` (ties keep the earlier request) and returns `true`. `ApplyPendingState` re-validates `pendingState` at stage 0, applies or silently discards, always clears `pendingState`, and logs applied transitions. `TriggerScram` is a no-op if already in `ScramEmergencyState`; otherwise switches immediately, clears `pendingState`, and logs `StateChange` / `Critical` (source: operator). States are stateless singletons or hold only data derived from `ReactorContext`, and transitions never read the clock or `IRandomSource`.

  `ColdShutdownState` does not accept `OverheatingAlertState`; protection before startup is the operator SCRAM and a safe value of `StartupPowerThresholdMw` (known, accepted limitation).

  Commands that were planned (pending) before a SCRAM stay pending.

  **Situation → Result Table**

  | # | Situation | Result |
  | :-: | :--- | :--- |
  | 1 | Sensor request pending + operator SCRAM in same step | SCRAM wins; `pendingState` is cleared |
  | 2 | Sensor / `ControlRoom` / state request after SCRAM | Rejected by `ScramEmergencyState.AcceptsTransitionTo` |
  | 3 | Two requests in one step | Higher `SafetyPriority` wins; ties keep the earlier request |
  | 4 | Request accepted at request time, but state changed before stage 0 | Re-validated at stage 0; discarded if no longer accepted |
  | 5 | Rod command after SCRAM (or same step before physics) | `AdjustControlRods` returns `false`; discarded and logged once by the command (not by `Reactor`) as `Command` / `Warning` ("rejected by interlock"), never retried; no physical effect |
  | 6 | SCRAM pressed while paused (planning mode) | `SimulationFacade.TriggerScram()` (sole caller of `internal` `TriggerScramCommand` ctor) calls `CommandQueue.EnqueueImmediate(cmd)` into committed buffer without touching pending list (ignoring a duplicate SCRAM already in `committedCommands`, no log spam); UI displays "SCRAM queued" via `ShipTelemetryDto.ScramQueued`; executes in stage 1 of first step after resume; not undoable; button always enabled |
  | 7 | Empty/full command queue or no `Commit` | Does not block SCRAM |
  | 8 | Dead-end / reset check | Only exit from `ScramEmergencyState` is the owned recovery above; no operator "reset" command in MVP |
  | 9 | `VoyageOutcomeEvaluator` meltdown counter | Counts core temperature only; unaffected by state changes |
  | 10 | Save/load | Stores `currentState` and `pendingState` by `GetStateName()`; `Reactor` resolves via injected `IReadOnlyDictionary<string, IReactorState>` (no `switch`) |
  | 11 | Determinism | Stateless/context-derived states; no clock or `IRandomSource` in transitions |

  **Required xUnit Edge-Case Tests:** sensor request pending + SCRAM same step; request after SCRAM rejected; two requests priority/tie; request discarded at stage 0; rod withdraw after SCRAM rejected and logged once; SCRAM in pause leaves two planned commands pending; duplicate SCRAM while paused is de-duplicated (no duplicate command or log spam); SCRAM → Cold → Normal recovery with hysteresis and no flapping; rejected requests unlogged and applied logged once; save/load round-trip of `currentState` and `pendingState` by name.
* **PL:** Jednolity mechanizm przejść stanów i SCRAM (D20): żądania sensorów/stanów trafiają do `pendingState` i są stosowane w etapie 0 kolejnego kroku, a `TriggerScramCommand` (konstruktor `internal`, przez `EnqueueImmediate` z deduplikacją bez spamu w logach) działa natychmiast w etapie 1 i pozostawia zaplanowane wcześniej komendy jako oczekujące; `IReactorState` ma `SafetyPriority` i `AcceptsTransitionTo`, `ScramEmergency` dopuszcza tylko `ColdShutdown` (plus no-op do siebie), `ColdShutdown` nie przyjmuje `OverheatingAlert` (znane, zaakceptowane ograniczenie — ochroną przed rozruchem jest SCRAM i bezpieczna wartość `StartupPowerThresholdMw`), a zapis/odczyt odtwarza `currentState` i `pendingState` po nazwie.

---

## Naming Unification (Rename Table)

All legacy names discovered during documentation audit are mapped to their canonical names below.

| Legacy Name / Concept | Unified Canonical Name | Reason / Reference |
| :--- | :--- | :--- |
| `IcebreakerInc` | `BorealIceworks` | Final project and repository branding |
| `Turn`-based / `ExecuteTurn()` | Real-time fixed-step `Update(realDeltaSeconds)` / internal `Step(fixedDtSeconds)` | D1, D6, D17 |
| `deadlineTurns` | `deadlineSeconds` | D2 (SI seconds) |
| `refreezeToleranceTurns` | `refreezeToleranceSeconds` | D2 (SI seconds) |
| `DecideTurnActions(ship, sector)` | `DecideActions(ship, sector, simTimeSeconds)` | D2, D6, UML alignment |
| `TurnCommandQueue` / `EnqueueAndExecute` | `CommandQueue` / `Enqueue(cmd)`, `EnqueueImmediate(cmd)`, `CommitPending()`, `UndoLastPending()`, `DrainCommitted()` | D5, D20 |
| `TelemetryDto` | `ShipTelemetryDto` (immutable record) | D17 |
| `GetSensorAccuracy` | `GetRadarPrecision` | Matches `IHull` and `RadarFogOfWarProxy` (meters, 1-sigma) |
| `GetIceBreakingPower` | `GetIceBreakingPowerMw` | D2 (MW suffix) |
| `*Level` / `*Insertion` | `*Ratio` | Normalized 0..1 naming |
| `dailySalary` | `salaryCreditsPerSecond` | D2 (SI seconds) |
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
