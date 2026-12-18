# Technical Architecture Plan – Boreal Iceworks

See [`docs/decisions.md`](decisions.md) (D1–D12) for the rationale behind every architectural choice and the full naming unification table.

---

## 1. Module Separation (SOLID: SRP & DIP)
* **`BorealIceworks.Core` (C# Class Library):** Pure deterministic domain model, fixed-timestep thermodynamics, power grid allocation, navigation, contract evaluation, and JSON serialization. Zero dependencies on `Raylib-cs`, UI types, the system clock, `new Random()`, or `Random.Shared`.
* **`BorealIceworks.UI2D` (Desktop 2D Client – `Raylib-cs`):** 16-bit pixel-art rendering, `Camera2D` interactive map, slide-out drawers, and input translation. Communicates with `Core` strictly through `SimulationFacade` and reads immutable `ShipTelemetryDto` records.
* **`BorealIceworks.Tests` (xUnit):** Deterministic unit tests using `SeededRandomSource` and fixed `dt` steps covering reactor state transitions, thermal balance, deferred state switches, power load shedding, command lifecycle, and `VoyageOutcome`.

All collections exposed outside domain classes use `IReadOnlyList<T>`.

---

## 2. Simulation Loop, Time Scale & Configuration (D1, D2, D6, D7)

### 2.1 Fixed-Timestep Accumulator
`SimulationFacade.Update(realDeltaSeconds)` accumulates `realDeltaSeconds * speedMultiplier * GameSecondsPerRealSecond` (default `60` sim-seconds per real second at `1x`). While paused, nothing is added. While `accumulatorSeconds >= FixedStepSeconds` (default `1.0` sim-second) and step count `< MaxStepsPerUpdate` (default `20`), it executes `Step(fixedDtSeconds)`. Any surplus past the cap is discarded and logged as a warning in `ISimulationEventLog`.

### 2.2 Fixed 10-Stage Step Order (`Step(fixedDtSeconds)`)
1. Apply committed operator commands.
2. `IShipController` decides actions (AI in Phase 2).
3. Apply any deferred `pendingState` on `Reactor`, then run physics via the active `IReactorState`.
4. Primary/secondary coolant loops and `SteamGenerator` heat transfer.
5. `Turbine`, `Condenser`, and `Generator` compute electrical output (`MWe`).
6. `ShipPowerGrid` allocates power via the **Composite** hierarchy (`IPowerConsumer`), shedding from lowest `Priority` upwards on deficit.
7. Ship movement, ice resistance (`IIceTerrain`), and hull wear (`IHull`).
8. Sensors measure values and notify `ISensorObserver` subscribers (`AlarmSystem`, `BlackBoxLogger`).
9. Reactor state transitions requested by observers / `ControlRoom` are stored as `pendingState` and applied at the start of the next step.
10. Economy, contract progress, `VoyageOutcome` check, and immutable `ShipTelemetryDto` snapshot generation.

### 2.3 SI Units, Configuration & Save Versioning
* All physical fields carry SI unit suffixes (`s`, `MW` [`MWt`/`MWe`], `°C`, `m`, `kg`, `MJ`).
* External JSON files: `data/physics.json`, `data/contracts.json`, `data/factions.json`, and `data/sectors.json`, deserialized into immutable config records and injected. C# `PhysicsConstants` provides defaults/fallbacks only.
* `savegame.json` carries top-level `schemaVersion` (`int`, starting at `1`); unknown versions produce an explicit error rather than crashing.

---

## 3. Core Infrastructure (D3, D4, D8)
* **`IRandomSource` / `SeededRandomSource(int seed)`:** Injected into `RadarFogOfWarProxy`, emergency generation, and `WeatherState`.
* **`ISimulationEventLog` / `SimulationEvent`:** Immutable record `(SimTimeSeconds, Category, Severity, Message)` capturing alarms, commands, emergencies, accumulator warnings, and reactor state changes. Drives the alarm log, Black Box debrief, and `A`–`F` safety rating.
* **`VoyageOutcome`:** `{ InProgress, Completed, FailedMeltdown, FailedHullLost, FailedDeadline }`, exposed by `SimulationFacade` to `SummaryScreen`.

---

## 4. Design Patterns Overview (9 Patterns)
1. **State (`IReactorState` – Primary Pattern):** Encapsulates physics and interlocks across `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState` (`02_reactor_and_state.puml`).
2. **Observer (`ISensorObserver`):** `Sensor` subclasses (`TemperatureSensor`, `PressureSensor`, `RadiationSensor`) notify `AlarmSystem` and `BlackBoxLogger`, both recording into `ISimulationEventLog` (`02_reactor_and_state.puml`).
3. **Facade (`SimulationFacade`):** Single entry point shielding `BorealIceworks.UI2D` from internal domain classes (`01_architecture_overview.puml`).
4. **Command (`IControlCommand` + `CommandQueue`):** Queues pending commands in pause (`Enqueue`), executes on commit (`CommitPending(simTimeSeconds)`), allows `UndoLastPending()` only on pending commands, and stores read-only `executedHistory` (`03_ship_ice_emergencies.puml`).
5. **Decorator (`IHull` / `HullDecorator`):** Modular layered upgrades (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`) around `StandardHull` (`03_ship_ice_emergencies.puml`).
6. **Proxy (`IIceSectorData` / `RadarFogOfWarProxy`):** Wraps `RealIceSector` to mask true ice thickness with radar uncertainty via `IRandomSource` (`03_ship_ice_emergencies.puml`).
7. **Strategy (`IShipController`):** Swaps between `ManualPlayerController` and AI captain strategies (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy` – Phase 2) via `DecideActions(ship, sector, simTimeSeconds)` (`04_world_factions_fleet.puml`).
8. **Abstract Factory (`IFactionMissionFactory`):** Produces cohesive contract and nuclear fuel bundles for `OilConsortiumFactory`, `TransportLeagueFactory`, and `PolarInstituteFactory` (`04_world_factions_fleet.puml`).
9. **Composite (`IPowerConsumer` / `PowerSubsystemGroup`):** Treats individual consumers (`PropulsionMotor`, `AntiFreezeHeater`, `RadarSystem`) and groups uniformly for priority-based load shedding inside `ShipPowerGrid` (`05_power_grid_composite.puml`).

### Declared Polymorphic Interfaces (Course Form – D10)
`IReactorState`, `IIceSectorData`, and `IShipController` (see [`docs/decisions.md`](decisions.md) D10 for how concrete implementations differ).

---

## 5. Interactive Map & Pixel-Art Rendering Pipeline (`BorealIceworks.UI2D`)

### 5.1 Crisp 16-Bit Pixel-Art Scaling
* Render to a fixed logical `RenderTexture2D` (e.g., `640×360` or `960×540`) using `TextureFilter.Point` (nearest-neighbor filtering), then scale cleanly to desktop resolution (`1280×720` or `1920×1080`) with sharp pixel edges.

### 5.2 Pannable & Zoomable Arctic Navigation Chart
The top pull-down drawer embeds an interactive sector map powered by `Raylib.Camera2D`:
* **Viewport Clipping (`BeginScissorMode`):** Keeps panned/zoomed sectors strictly inside the inner chart frame without overlapping bulkhead frames or the bottom reactor strip.
* **Drag-Panning & Keyboard Scroll:** Holding `Right Mouse Button` or `Middle Mouse Button` updates `camera.Target -= Raylib.GetMouseDelta() / camera.Zoom` (clamped to map bounds); `WASD` / Arrow keys pan smoothly.
* **Cursor-Centered Zoom (`GetScreenToWorld2D`):** `Raylib.GetMouseWheelMove()` adjusts `camera.Zoom` (`0.75x` to `2.5x`) anchored under the cursor.
* **Sector Selection & Waypoint Plotting:** Left-clicking converts screen coordinates to grid indices `(col, row)`, displaying `RadarFogOfWarProxy` data (`GetEstimatedIceThickness()`, `GetUncertaintyMargin()`, `GetTerrain()`) and allowing active sonar scans or waypoints.
* **Polar Overview Minimap *(Phase 2)*:** Synchronized polar projection showing the active `Camera2D` viewport box; deferred per D12.
