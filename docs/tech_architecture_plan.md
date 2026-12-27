# Technical Architecture Plan – Boreal Iceworks

See [`docs/decisions.md`](decisions.md) (D1–D20) for the rationale behind every architectural choice and the full naming unification table.

---

## 1. Module Separation (SOLID: SRP & DIP)
* **`BorealIceworks.Core` (C# Class Library):** Pure deterministic domain model, fixed-timestep thermodynamics, power grid allocation, navigation, contract evaluation, and JSON serialization. Zero dependencies on `Raylib-cs`, UI types, the system clock, `new Random()`, or `Random.Shared`.
* **`BorealIceworks.UI2D` (Desktop 2D Client – `Raylib-cs`):** 16-bit pixel-art rendering, `Camera2D` interactive map, slide-out drawers, and input translation. Communicates with `Core` strictly through `SimulationFacade` and reads immutable DTO records (`ShipTelemetryDto`, `SectorIntelDto`, `WeatherDto`, `ContractDto`, `PlannedControlsDto`).
* **`BorealIceworks.Tests` (xUnit):** Deterministic unit tests using `SeededRandomSource` and fixed `dt` steps.

All collections exposed outside domain classes use `IReadOnlyList<T>`.

---

## 2. Simulation Loop, Time Scale & Configuration (D1, D2, D6, D7, D20)

### 2.1 Fixed-Timestep Accumulator
`SimulationFacade.Update(realDeltaSeconds)` accumulates `realDeltaSeconds * speedMultiplier * GameSecondsPerRealSecond` (default `60`, tutorial e.g. `120`, configured in `data/physics.json`). While paused, nothing is added. While `accumulatorSeconds >= FixedStepSeconds` (default `1.0` sim-second) and step count `< MaxStepsPerUpdate` (default `20`), it executes `internal Step(fixedDtSeconds)`. Any surplus past the cap is discarded and logged **once per overflow episode** in `ISimulationEventLog`.

### 2.2 Fixed 8-Stage Step Order (Stages 0–7)
0. `Reactor.ApplyPendingState()` — applies `pendingState` collected during the previous step (requests from sensors, `ControlRoom`, and states) so interlocks of a newly entered state apply to the commands of this step.
1. `IShipController.DecideActions(...)` supplies commands (`ManualPlayerController` returns `CommandQueue.DrainCommitted()`); commands execute, `TriggerScramCommand` switches to `ScramEmergencyState` immediately and clears `pendingState`, and executed commands are stamped with simulation time and logged to `ISimulationEventLog`.
2. Emergencies: roll new events (via `IRandomSource`), call `Tick(fixedDtSeconds)` on active ones, and resolve via `RepairTeam`.
3. `ReactorPlant.Step(fixedDtSeconds)`: reactor physics via `IReactorState` (states may call `Reactor.SetState` to request a deferred transition), primary/secondary loops, steam generator, turbine/condenser/generator.
4. `ShipPowerGrid` allocation via **Composite** (inside `ReactorPlant`).
5. Navigation and hull wear using `RealIceSector` (`ArcticMap.GetRealSectorAt(col, row)`).
6. Sensors measure and notify `ISensorObserver` subscribers (`AlarmSystem`, `BlackBoxLogger`); sensors/`ControlRoom` call `Reactor.SetState` to request a deferred transition for stage 0 of the next step.
7. Economy, contract progress, `VoyageOutcomeEvaluator` check, and immutable `ShipTelemetryDto` snapshot generation.

### 2.3 Coherent SI-Based Units, Configuration & Save Versioning
* All physical fields carry unit suffixes (`s`, `MW` [`MWt`/`MWe`], `°C`, `m`, `kg`, `MJ`). Normalized ratios (`wear`, `integrity`, `precision`, `thermalInsulation`) use `0..1`; `radarPrecision` is expressed in **meters (1-sigma)**.
* External JSON files: `data/physics.json` (including D20 hysteresis thresholds: `ScramRecoveryTemperatureC`, `StartupPowerThresholdMw`, `ShutdownPowerThresholdMw`, `OverheatClearTemperatureC`, `FrozenThawTemperatureC`), `data/contracts.json`, `data/factions.json`, and `data/sectors.json`. C# `PhysicsConstants` provides defaults/fallbacks only.
* `savegame.json` carries `schemaVersion` (`int`, starting at `1`), `seed`, `drawCount`, `accumulatorSeconds`, simulation time, `currentState` name, and `pendingState` name. It stores no command lists; pending (planned) commands are not persisted, and `SaveGame` is rejected with a clear error when the committed-command buffer is not empty.

---

## 3. Core Infrastructure & Aggregates (D3, D4, D8, D13–D17, D20)
* **`IRandomSource` / `SeededRandomSource(seed, drawCount)`:** Exposes `DrawCount : long` for exact save/load sequence restoration.
* **`ISimulationEventLog` / `SimulationEvent`:** Immutable record `(SimTimeSeconds, Category, Severity, Message)` with enums `EventCategory { Alarm, Command, Emergency, StateChange, Navigation, System }` and `EventSeverity { Info, Warning, Critical }`. Alarms are edge-triggered (entered/cleared).
* **`ReactorPlant` Aggregate (D13):** Owns `Reactor`, `PrimaryLoop`, `SteamGenerator`, `SecondaryLoop`, `Turbine`, `Condenser`, `Generator`, `ShipPowerGrid`, `EmergencyCoolingSystem`, and `AntiFreezeHeater`. `IcebreakerShip` is composed of `ReactorPlant`, `ControlRoom`, and `NavigationState`.
* **Navigation & Emergencies (D14, D15):** `Route` + `NavigationState` driven by `SetTargetSpeedCommand`, `TriggerSonarScanCommand`, and `TriggerScramCommand`. `IEmergencyEvent` exposes `Tick(fixedDtSeconds)` and `IsResolved`.
* **Deterministic Fog of War (D16):** `RadarFogOfWarProxy` caches noise once at scan/exploration and returns `UnknownIceTerrain` before exploration; getters are pure and never call `IRandomSource`. `ArcticMap.GetSectorAt` returns the proxy; internal `GetRealSectorAt` returns `RealIceSector` for stage 5.
* **Facade & DTOs (D17, D20):** `SimulationFacade` provides `SetPaused(bool)`, `IsPaused`, `SetSpeedMultiplier(int)`, `TriggerScram()`, `QueueCommand(IControlCommand)`, `CommitPendingCommands()`, `UndoLastPendingCommand()`, `GetEvents()`, `GetSectorIntel(col, row)`, `GetWeatherSnapshot()`, `GetContractSnapshot()`, `GetPlannedValues()`, `GetTelemetrySnapshot()`, `GetVoyageOutcome()`, `SaveGame(string)`, and `LoadGame(string)`. `Step` is `internal`. `VoyageOutcomeEvaluator` tracks the consecutive-seconds-over-critical-temp counter. `IHull` adds `GetIntegrityRatio()` and `GetArmorRatio()`; `HullDecorator` methods are `virtual` and delegate to `wrappedHull`; `IcebreakerShip.UpgradeHull` accepts `Func<IHull, HullDecorator>`.

---

## 4. Design Patterns Overview (9 Patterns)
1. **State (`IReactorState` – Primary Pattern):** Encapsulates physics, `SafetyPriority`, `AcceptsTransitionTo`, and interlocks across `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState` (`02_reactor_and_state.puml`).
2. **Observer (`ISensorObserver`):** `Sensor` subclasses notify `AlarmSystem` and `BlackBoxLogger`, both recording edge-triggered events to `ISimulationEventLog` (`02_reactor_and_state.puml`).
3. **Facade (`SimulationFacade`):** Single entry point shielding `BorealIceworks.UI2D` from internal domain classes (`01_architecture_overview.puml`).
4. **Command (`IControlCommand` + `CommandQueue`):** `Enqueue`, `EnqueueImmediate`, `UndoLastPending` (pause/planning only), `CommitPending`, `DrainCommitted`. Commands execute only in `Step` stage 1 and log to `ISimulationEventLog` (`03_ship_ice_emergencies.puml`).
5. **Decorator (`IHull` / `HullDecorator`):** Modular layered upgrades (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`) with `virtual` delegating base methods (`03_ship_ice_emergencies.puml`).
6. **Proxy (`IIceSectorData` / `RadarFogOfWarProxy`):** Wraps `RealIceSector` with cached noise sampled once via `IRandomSource` (`03_ship_ice_emergencies.puml`).
7. **Strategy (`IShipController`):** Swaps between `ManualPlayerController` (draining `CommandQueue`) and AI captain strategies (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy` – Phase 2) (`04_world_factions_fleet.puml`).
8. **Abstract Factory (`IFactionMissionFactory`):** Produces cohesive contract and fuel bundles for `OilConsortiumFactory` (`MOXFuel`, MVP playable), `PolarInstituteFactory` (low-enriched `UraniumFuel` + `IcebreakingRouteContract` variant, MVP playable), and `TransportLeagueFactory` (Phase 2) (`04_world_factions_fleet.puml`).
9. **Composite (`IPowerConsumer` / `PowerSubsystemGroup`):** Treats individual consumers and groups uniformly; `ShipPowerGrid` flattens to leaves and sheds from lowest leaf `Priority` upwards (`05_power_grid_composite.puml`).

### Declared Polymorphic Interfaces (Course Form – D10)
`IReactorState`, `IIceSectorData`, and `IShipController`.

---

## 5. Planned Unit Tests (`BorealIceworks.Tests`)
* **State & SCRAM arbitration (D20):** Pending sensor request + operator SCRAM in the same step ends in `ScramEmergencyState` with empty `pendingState`; post-SCRAM sensor/state requests are rejected; two requests honor `SafetyPriority` with ties keeping the first; stale requests are re-validated and discarded at stage 0; rod withdrawal after SCRAM is rejected and logged once.
* **Pause SCRAM isolation (D20):** SCRAM in pause with two planned commands enqueues only `TriggerScramCommand` via `EnqueueImmediate`, leaves planned commands pending, and executes on the first step after resume.
* **Hysteresis & logging (D20):** `ScramEmergencyState` → `ColdShutdownState` → `NormalOperationState` recovery without flapping; rejected requests are unlogged and applied transitions are logged once.
* **Deterministic proxy:** Repeated `RadarFogOfWarProxy` reads never advance `SeededRandomSource.DrawCount` and return `UnknownIceTerrain` before exploration.
* **Accumulator edge cases:** Paused updates add 0; lag spikes hit `MaxStepsPerUpdate` and log overflow warning **once per episode**.
* **Shedding order:** `ShipPowerGrid` sheds lowest leaf `Priority` across nested `PowerSubsystemGroup`s regardless of group `Priority`.
* **Save/load RNG & state restore:** Restoring `SeededRandomSource(seed, drawCount)` and `currentState`/`pendingState` by name reproduces identical subsequent random values and state.
* **`schemaVersion` validation:** Loading an unsupported `schemaVersion` returns a clear validation error without crashing.
* **Outcome priority:** `VoyageOutcomeEvaluator` correctly prioritizes `FailedMeltdown` / `FailedHullLost` / `FailedDeadline` vs. `Completed`.

---

## 6. Interactive Map & Pixel-Art Rendering Pipeline (`BorealIceworks.UI2D`)
* **Crisp 16-Bit Scaling:** Render to a fixed logical `RenderTexture2D` (e.g., `640×360` or `960×540`) using `TextureFilter.Point`, then scale cleanly to desktop resolution.
* **Pannable & Zoomable Navigation Chart:** Uses `Raylib.Camera2D` with `BeginScissorMode` clipping, right/middle-mouse drag panning, `WASD`/Arrow panning, cursor-centered wheel zoom (`0.75x`–`2.5x`), and left-click sector selection reading `SectorIntelDto`.
* **Polar Overview Minimap *(Phase 2)*:** Deferred per D12.
