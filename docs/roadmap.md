# Boreal Iceworks — Implementation Roadmap

Source of truth: real-time simulation with fixed timestep (D1). Paths are relative to `src/BorealIceworks.Core/` (tests in `tests/BorealIceworks.Tests/`).

## Phase 0 — Scaffold
- [X] **0.1 Repo cleanup & build props** — `Directory.Build.props`, `.gitignore`, remove `Class1.cs` / `UnitTest1.cs`, create folder layout — *Depends on:* none — *DoD:* `dotnet build BorealIceworks.slnx` and `dotnet test` pass on `net11.0` with `Nullable` and `ImplicitUsings` enabled.
- [X] **0.2 Data skeletons & math defaults** — `data/physics.json`, `data/contracts.json`, `data/factions.json`, `data/sectors.json`, `MathUtil.cs` (clamp, `IsFinite`), `PhysicsConstants.cs` — *Depends on:* 0.1 — *DoD:* xUnit tests verify `MathUtil` clamps min/max, rejects `NaN`/`Infinity`, and `PhysicsConstants` defaults are positive and finite.

## Phase 1 — Infrastructure
- [X] **1.1 Deterministic RNG** — `IRandomSource.cs`, `SeededRandomSource.cs` (with `DrawCount`) — *Depends on:* 0.2 — *DoD:* xUnit tests verify equal seeds produce identical sequences, `DrawCount` increments per draw, and `(seed, drawCount)` restoration reproduces subsequent values.
- [X] **1.2 Event log** — `SimulationEvent.cs`, `EventCategory`, `EventSeverity`, `ISimulationEventLog.cs` — *Depends on:* 0.2 — *DoD:* xUnit tests verify chronological ordering, empty-log reads, and rejection of null/invalid events.
- [X] **1.3 Physics config records** — immutable config records loaded from `data/physics.json` (including D20 hysteresis thresholds) — *Depends on:* 0.2 — *DoD:* xUnit tests verify valid deserialization and clear errors on missing required fields or out-of-range values.

## Phase 2 — Fuel and Core
- [X] **2.1 Fuel hierarchy** — `Fuel.cs`, `UraniumFuel.cs`, `MOXFuel.cs`, `RadioactiveWaste.cs` — *Depends on:* 1.3 — *DoD:* xUnit tests verify depletion bounds at zero mass, `UraniumFuel` vs. `MOXFuel` thermal/waste differences, and waste activity monotonicity over `elapsedSeconds`.
- [X] **2.2 Rods, moderator & core** — `FuelRod.cs`, `ControlRod.cs`, `Moderator.cs`, `ModeratorType`, `ReactorCore.cs` (incl. xenon) — *Depends on:* 2.1 — *DoD:* xUnit tests verify rod insertion clamped to `[0, 1]`, xenon poisoning bounds, and non-negative thermal output for zero or negative `dt`.

## Phase 3 — Reactor State Pattern
- [X] **3.1 State interface & 5 states** — `IReactorState.cs` (`SafetyPriority`, `AcceptsTransitionTo`), `ColdShutdownState.cs`, `NormalOperationState.cs`, `OverheatingAlertState.cs`, `FrozenLoopState.cs`, `ScramEmergencyState.cs`, `ReactorContext.cs` — *Depends on:* 2.2 — *DoD:* xUnit tests verify allowed transitions vs. rejected requests (including post-SCRAM rejection), `SafetyPriority` ordering, `ScramEmergencyState` -> `ColdShutdownState` -> `NormalOperationState` recovery with hysteresis and no flapping, and interlock blocks.
- [X] **3.2 Reactor coordinator** — `Reactor.cs` (`SetState`, `ApplyPendingState`, `TriggerScram`, `UpdateTick`, `AdjustControlRods`, `GetThermalPowerMw`, injected `IReadOnlyDictionary<string, IReactorState>`) — *Depends on:* 1.2, 3.1 — *DoD:* xUnit tests verify pending sensor request + SCRAM in same step ends in `ScramEmergencyState` with empty `pendingState`, two requests honor priority/ties, stale requests discard at stage 0, rejected requests are unlogged while applied ones log once, rod withdrawal after SCRAM is rejected and logged once, and `NaN`/negative `dt` are guarded.

## Phase 4 — Sensors / Observer
- [X] **4.1 Sensors & subclasses** — `Sensor.cs`, `TemperatureSensor.cs`, `PressureSensor.cs`, `RadiationSensor.cs` — *Depends on:* 3.2 — *DoD:* xUnit tests verify reading clamps, malfunction skew/fault behavior, and safe `Notify()` when no observers are subscribed.
- [X] **4.2 Observers & control room** — `ISensorObserver.cs`, `AlarmSystem.cs`, `BlackBoxLogger.cs` (edge-triggered), `ControlRoom.cs` — *Depends on:* 1.2, 4.1 — *DoD:* xUnit tests verify `BlackBoxLogger` and `AlarmSystem` log only on threshold enter/clear edges and never duplicate entries every step.

## Phase 5 — Cooling and Power
- [X] **5.1 Cooling & safety loops** — `Pump.cs`, `ICoolingSystem.cs`, `ISafetySystem.cs`, `PrimaryLoop.cs`, `SecondaryLoop.cs`, `SteamGenerator.cs`, `AntiFreezeHeater.cs`, `EmergencyCoolingSystem.cs` — *Depends on:* 3.2, 4.2 — *DoD:* xUnit tests verify pump flow clamped to `[0, 1]`, zero-flow overheating path, finite water reserve depletion in `EmergencyCoolingSystem`, and `AntiFreezeHeater` warming scaled by power ratio.
- [X] **5.2 Power conversion** — `Turbine.cs`, `Condenser.cs`, `Generator.cs` — *Depends on:* 5.1 — *DoD:* xUnit tests verify zero steam yields zero electrical output and turbine/condenser outputs remain finite under extreme temperatures.
- [ ] **5.3 Power grid Composite** — `IPowerConsumer.cs`, `PropulsionMotor.cs`, `RadarSystem.cs`, `PowerSubsystemGroup.cs`, `ShipPowerGrid.cs`, `PowerDistribution.cs` — *Depends on:* 5.2 — *DoD:* xUnit tests verify nested group aggregation, zero-supply brownout handling, and leaf-level shedding from lowest leaf `Priority` upwards regardless of group `Priority`.
- [ ] **5.4 ReactorPlant step** — `ReactorPlant.cs` (stages 3–4, one-step-lag explicit Euler cooling) — *Depends on:* 5.3 — *DoD:* xUnit tests verify cooling loops read end-of-previous-step temperatures and energy remains finite over 1,000 fixed steps.

## Phase 6 — Weather
- [ ] **6.1 WeatherState** — `WeatherState.cs` (wired into pipeline heat loss using `IRandomSource`) — *Depends on:* 1.1, 5.4 — *DoD:* xUnit tests verify deterministic weather evolution for a fixed seed and higher heat-loss multipliers during colder/blizzard conditions.

## Phase 7 — Commands
- [ ] **7.1 Control commands & queue** — `IControlCommand.cs`, `AdjustControlRodsCommand.cs`, `SetPumpFlowCommand.cs`, `ToggleAntiFreezeHeaterCommand.cs`, `SetTargetSpeedCommand.cs`, `TriggerSonarScanCommand.cs`, `TriggerScramCommand.cs`, `CommandQueue.cs` (`Enqueue`, `EnqueueImmediate`, `UndoLastPending`, `CommitPending`, `DrainCommitted`, D5, D20) — *Depends on:* 5.4 — *DoD:* xUnit tests verify `UndoLastPending()` removes only uncommitted commands, `EnqueueImmediate` writes directly to committed without touching pending and ignores a duplicate `TriggerScramCommand` when an identical SCRAM already waits in `committedCommands` (no log spam), `DrainCommitted()` clears the buffer, SCRAM in pause with two planned commands keeps both planned commands pending and executes on first step after resume, and rod withdrawal after SCRAM is rejected and logged once.

## Phase 8 — Ice, Hull, Navigation
- [ ] **8.1 Ice terrain & fog-of-war proxy** — `IIceTerrain.cs`, `YoungIce.cs`, `MultiYearIce.cs`, `IceRidge.cs`, `UnknownIceTerrain.cs`, `IIceSectorData.cs`, `RealIceSector.cs`, `RadarFogOfWarProxy.cs` (cached noise), `ArcticMap.cs` (`GetSectorAt` / internal `GetRealSectorAt`) — *Depends on:* 1.1 — *DoD:* xUnit tests verify repeated proxy reads do not advance `SeededRandomSource.DrawCount`, unexplored sectors return `UnknownIceTerrain`, and out-of-bounds coordinates are handled safely.
- [ ] **8.2 Hull & decorators** — `IHull.cs`, `StandardHull.cs`, `HullDecorator.cs`, `ReinforcedBowDecorator.cs`, `ThermalInsulationDecorator.cs`, `SonarArrayDecorator.cs` — *Depends on:* 0.2 — *DoD:* xUnit tests verify stacked decorators compose correctly via `virtual` delegation, integrity clamps at `0`, and negative damage is ignored.
- [ ] **8.3 Route & navigation** — `Route.cs`, `NavigationState.cs` — *Depends on:* 8.1 — *DoD:* xUnit tests verify empty-route guards, waypoint advancement, and distance/progress clamped to valid route bounds.

## Phase 9 — Ship and Emergencies
- [ ] **9.1 Ship & controller** — `IShipController.cs`, `ManualPlayerController.cs`, `IcebreakerShip.cs`, `RepairTeam.cs` — *Depends on:* 6.1, 7.1, 8.2, 8.3 — *DoD:* xUnit tests verify speed clamping under ice resistance, `UpgradeHull(Func<IHull, HullDecorator>)` wrapping, and safe handling when no repairs are needed.
- [ ] **9.2 Emergency events** — `IEmergencyEvent.cs`, `FrozenValvesEvent.cs`, `SensorMalfunctionEvent.cs` — *Depends on:* 4.1, 5.1, 9.1 — *DoD:* xUnit tests verify `Tick(fixedDtSeconds)` escalation, active effect application, and clean `IsResolved` reset via `RepairTeam`.

## Phase 10 — Factions and Contracts
- [ ] **10.1 Contracts & factories** — `FactionType`, `Contract.cs`, `IcebreakingRouteContract.cs`, `VoyageProgress.cs`, `IFactionMissionFactory.cs`, `OilConsortiumFactory.cs`, `PolarInstituteFactory.cs` (MVP) — *Depends on:* 2.1, 8.3, 9.1 — *DoD:* xUnit tests verify `OilConsortiumFactory` pairs `MOXFuel` with high-reward/tight-deadline contract, `PolarInstituteFactory` pairs low-enriched `UraniumFuel` with lower-reward/longer-deadline/lower-risk contract, and deadline expiry returns `IsFailed == true`.

## Phase 11 — World, Facade, Persistence
- [ ] **11.1 Company & outcome evaluation** — `Company.cs`, `VoyageOutcomeEvaluator.cs`, `VoyageOutcome` — *Depends on:* 10.1 — *DoD:* xUnit tests verify outcome priority (`FailedMeltdown`, `FailedHullLost`, `FailedDeadline`, `Completed`), consecutive over-temp reset on cooling, and exact reward boundaries.
- [ ] **11.2 DTOs & SimulationFacade** — `ShipTelemetryDto.cs`, `SectorIntelDto.cs`, `WeatherDto.cs`, `ContractDto.cs`, `PlannedControlsDto.cs`, `SimulationFacade.cs` (`TriggerScram`, accumulator, pause/speed, internal `Step` stages 0–7) — *Depends on:* 11.1 — *DoD:* xUnit tests verify paused updates add `0`, overflow logs once per episode, `TriggerScram()` in pause leaves planned commands pending and executes on first step after resume, and a headless integration test simulates 60 s from cold start without UI with all telemetry finite.
- [ ] **11.3 JSON loaders & save/load** — JSON loaders for `data/*.json`, `SaveGame` / `LoadGame` (`schemaVersion`, `seed`, `drawCount`, `accumulatorSeconds`, sim time, `currentState`, `pendingState`; no command lists, pending commands not persisted) — *Depends on:* 1.1, 1.3, 11.2 — *DoD:* xUnit tests verify saving with a non-empty committed-command buffer returns a clear error, round-trip of the rest reproduces identical telemetry and RNG sequence, and unsupported `schemaVersion` returns a clear validation error.

## Phase 12 — UI2D MVP (Raylib)
- [ ] **12.1 Window & render target** — `RaylibGameWindow`, fixed logical `RenderTexture2D` (`TextureFilter.Point`) — *Depends on:* 11.2 — *DoD:* App opens cleanly, scales crisp pixel-art target, and closes without leaking GPU resources.
- [ ] **12.2 Reactor console & time controls** — reactor bay view, state badge, gauges, control sliders (one command on release), always-enabled `EMERGENCY SCRAM` (unaffected by `Ctrl+Z`), pause/speed (`1x`/`2x`/`3x`), planning/commit/undo-pending UI — *Depends on:* 12.1 — *DoD:* All inputs route exclusively through `SimulationFacade` and DTOs; undo affects only uncommitted pending commands and never cancels or reverses SCRAM.
- [ ] **12.3 Power, alarms & map** — `ShipPowerGrid` bars, alarm log, `Camera2D` map drawer with `BeginScissorMode`, weather/contract drawer — *Depends on:* 12.1 — *DoD:* Map stays clipped inside viewport bounds and overlays update from live DTOs without mutating RNG.
- [ ] **12.4 Loadout & Summary screens** — `LoadoutScreen` (Oil Consortium and Polar Institute playable; Transport League locked), `SummaryScreen` (Black Box debrief) — *Depends on:* 11.3, 12.2, 12.3 — *DoD:* Full loop runs Loadout → Voyage → Summary → restart/load using only `SimulationFacade`.

## Phase 13 — Close-out
- [ ] **13.1 UML/SOLID audit** — compare implemented classes/interfaces against `docs/uml/*.puml` — *Depends on:* 12.4 — *DoD:* Every non-Phase-2 UML class maps to an implementation and any justified deviation is documented.
- [ ] **13.2 Boundary-test pass & defense notes** — `NaN`, `dt`, clamps, null sweep; defense prep notes — *Depends on:* 13.1 — *DoD:* All xUnit tests pass with zero warnings and defense notes cover D1–D20 and the 9 design patterns.

## Phase 2 — Nice-to-Have
- [ ] **P2.1 AI captains & controller narrowing** — `CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy`, `HiredCaptain`, `Company.captains`; narrow `IShipController.DecideActions` parameter from `IcebreakerShip` to a read-only ship view — *Depends on:* 13.2 — *DoD:* AI strategies emit commands through the read-only view without mutating ship state directly.
- [ ] **P2.2 Frazil ice & backflush** — condenser frazil ice clogging and hot-water backflush action — *Depends on:* 13.2 — *DoD:* Backflush deterministically clears clogging with xUnit boundary coverage.
- [ ] **P2.3 Wake refreezing & ConvoyEscortContract** — `WeatherState.GetWakeRefreezeRate()`, `TransportLeagueFactory`, `ConvoyEscortContract` — *Depends on:* 13.2 — *DoD:* Transport League unlocks with wake-refreeze rules enforced and escort completion evaluated.
- [ ] **P2.4 StationPowerSupplyContract** — `StationPowerSupplyContract` (arrive, stay N hours, return) — *Depends on:* 13.2 — *DoD:* Contract tracks sustained energy delivery in `MJ` and handles brownout/timeout failure cleanly.
- [ ] **P2.5 SecondaryLoopLeak** — `SecondaryLoopLeak` emergency event — *Depends on:* 13.2 — *DoD:* Leak escalates via `Tick` and resolves cleanly via `RepairTeam`.
- [ ] **P2.6 Map & fleet UX** — player-drawn waypoints, port market/trading, polar overview minimap — *Depends on:* 13.2 — *DoD:* Drawn waypoints populate `Route` via `SimulationFacade` and minimap/market read DTOs only.
- [ ] **P2.7 Power & ram commands** — `AllocatePowerCommand` and ram maneuver — *Depends on:* 13.2 — *DoD:* Commands follow the pending/committed lifecycle and enforce numeric bounds.
- [ ] **P2.8 Shell polish** — `MainMenuScreen`, `Fleet Archive`, sound effects — *Depends on:* 13.2 — *DoD:* Menu launches voyages cleanly and audio triggers never block the fixed-timestep loop.
- [ ] **P2.9 Multiple sensors** — extra `TemperatureSensor` instances for core, primary loop and secondary loop — *Depends on:* 13.2 — *DoD:* Each sensor has its own source, name and alarm threshold, and alarms identify the sensor without changes to `Sensor` or observers.

## Risks
- **Numerical instability:** Explicit Euler with one-step lag can oscillate under large `dt` or sharp thermal spikes; mitigate with fixed timestep and clamping in `ReactorPlant`.
- **RNG desync:** Repeated UI or radar reads must never consume RNG draws; enforce caching in `RadarFogOfWarProxy` and persist `DrawCount`.
- **UI coupling leak:** Raylib views reading Core models instead of DTOs breaks DIP; enforce `SimulationFacade`-only access during Phase 12 review.
- **Tooling mismatch:** `net11.0` may be unavailable on the lecturer's machine; keep `TargetFramework` centralized in `Directory.Build.props` so downgrading is a one-line change.
