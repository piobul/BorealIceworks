# Boreal Iceworks
> *Keep the Core Cool. Keep the Route Open.*

A real-time (with tactical active pause and fixed physics timestep) nuclear icebreaker reactor operator and Arctic logistics simulator built in C# with a 16-bit pixel-art 2D interface (`Raylib-cs`).

---

## Overview

In **Boreal Iceworks**, you operate a nuclear-powered icebreaker for a private Arctic shipping company across privatized polar routes. Gameplay runs in **real time with active pause / planning mode (`Space`) and speed controls (`1x` / `2x` / `3x`)**, driven by a fixed-step physics accumulator (`FixedStepSeconds = 1.0`, `GameSecondsPerRealSecond = 60` by default, configurable in `data/physics.json`):

* **Reactor Engineering & Ship Power Grid (Base Console):** Regulate control rod insertion, primary coolant pumps, anti-freeze pipeline heaters, and priority-based electrical power distribution (`Composite` pattern) across propulsion, heating, and radar/sonar inside the `ReactorPlant` aggregate.
* **Interactive Arctic Navigation & Weather Drawers:** Open the pull-down navigation chart (`TAB` / `M`) to pan, zoom, and inspect ice sectors under deterministic *Fog of War* uncertainty (`Proxy` pattern). Pull up the environmental and contract drawer (`C` / `W`) to monitor sub-zero temperatures, blizzards, and contract deadlines in simulation seconds.

### MVP Scope Freeze (Stage 3 vs. Phase 2)
* **Stage-3 MVP (in scope):** 1 icebreaker ship, 1 `ReactorPlant` (nuclear reactor + loops + grid), manual player control, playable `IcebreakingRouteContract` (*Oil Consortium* with `MOXFuel` and *Polar Institute* with low-enriched `UraniumFuel`), predefined `Route` with target speed, sonar scan, and `TriggerScramCommand`, MVP emergencies (`FrozenValvesEvent`, `SensorMalfunctionEvent`) with `RepairTeam`, pre-voyage Loadout screen, and a simplified Arctic grid map.
* **Phase 2 (deferred):** AI captains and hiring (`HiredCaptain`/`Company.captains`), frazil ice condenser clogging, wake refreezing (`WeatherState.GetWakeRefreezeRate()`), hull icing, player-drawn waypoints, `ConvoyEscortContract` (*Transport League* locked), `StationPowerSupplyContract`, `SecondaryLoopLeak`, port market/trading, `Fleet Archive`, polar overview minimap, and audio/sound effects.

See [`docs/decisions.md`](docs/decisions.md) (D1–D20) for all recorded architectural decisions and plain-language rationale.

---

## Architecture & Design Patterns (9 Patterns)

The codebase follows **SOLID** principles with strict separation between the deterministic domain engine (`BorealIceworks.Core`) and the presentation layer (`BorealIceworks.UI2D`). All physical constants use **coherent SI-based units (`°C` and `MW` accepted)** loaded from JSON (`data/physics.json`), randomness is injected via `IRandomSource`, and domain events flow into a single `ISimulationEventLog`.

Each fixed simulation step runs stages **0–7** in strict order (`Reactor.ApplyPendingState()`, commands including immediate `TriggerScramCommand`, emergencies, `ReactorPlant.Step`, `ShipPowerGrid` allocation, navigation/hull wear on `RealIceSector`, sensors/observers requesting `SetState` for `pendingState`, and economy/contract/`VoyageOutcomeEvaluator`/telemetry snapshot).

1. **State (`IReactorState` – Primary Pattern):** Encapsulates reactor physics, `SafetyPriority`, `AcceptsTransitionTo`, and interlocks across `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState` (latched exit only to `ColdShutdownState`; deferred sensor/state requests apply at stage 0 of the next step; operator SCRAM via `TriggerScramCommand` takes effect immediately in stage 1, D20).
2. **Observer (`ISensorObserver`):** Decouples physical sensors (`TemperatureSensor`, `PressureSensor`, `RadiationSensor`) from `AlarmSystem` and `BlackBoxLogger`, both recording edge-triggered events to `ISimulationEventLog`.
3. **Facade (`SimulationFacade`):** Single entry point for the 2D UI (`Update(realDeltaSeconds)`, `SetPaused(bool)`, `IsPaused`, `SetSpeedMultiplier(int)`, `TriggerScram()`, `QueueCommand`, `CommitPendingCommands`, `UndoLastPendingCommand`, `GetTelemetrySnapshot`, `GetEvents`, `GetSectorIntel`, `GetWeatherSnapshot`, `GetContractSnapshot`, `GetPlannedValues`, `GetVoyageOutcome`, `SaveGame`, `LoadGame`). `Step` is `internal`.
4. **Command (`IControlCommand` / `CommandQueue`):** Queues pending operator commands in pause/planning mode (`Enqueue`, `EnqueueImmediate`, `UndoLastPending`, `CommitPending`, `DrainCommitted`). Commands execute only in `Step` stage 1 and log to `ISimulationEventLog` (no undo of executed physics; `TriggerScramCommand` bypasses planning).
5. **Decorator (`IHull` / `HullDecorator`):** Modular, layered hull upgrades (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`) with `virtual` delegating base members.
6. **Proxy (`IIceSectorData` / `RadarFogOfWarProxy`):** Wraps `RealIceSector` to cache seeded radar/sonar uncertainty margins sampled once at scan/exploration and returns `UnknownIceTerrain` before exploration.
7. **Strategy (`IShipController`):** Swaps cleanly between `ManualPlayerController` (draining `CommandQueue`) and AI captain strategies (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy` – Phase 2).
8. **Abstract Factory (`IFactionMissionFactory`):** Generates cohesive bundles of contracts and nuclear fuel batches (`UraniumFuel`, `MOXFuel`) tailored to each faction (*Oil Consortium* with `MOXFuel` and *Polar Institute* with low-enriched `UraniumFuel` playable in MVP; *Transport League* locked / Phase 2).
9. **Composite (`IPowerConsumer` / `PowerSubsystemGroup`):** Unifies single electrical consumers (`PropulsionMotor`, `AntiFreezeHeater`, `RadarSystem`) and grouped subsystems; `ShipPowerGrid` flattens to leaf consumers and sheds from lowest leaf `Priority` upwards when demand exceeds available `MWe`.

---

## Repository Structure

```text
BorealIceworks/
├── BorealIceworks.slnx         # .NET solution file
├── Directory.Build.props       # Shared MSBuild props (TargetFramework=net11.0, Nullable, ImplicitUsings)
├── README.md
├── docs/                       # Design docs, ADRs, roadmap, UI spec, screenshots, and PlantUML diagrams
│   ├── decisions.md            # Architecture decisions D1–D20 and naming unification table
│   ├── roadmap.md              # Sequential MVP & Phase 2 implementation checklist
│   ├── game_design_document.md # Core mechanics, emergencies, faction differences, MVP freeze
│   ├── tech_architecture_plan.md
│   ├── ui_design_spec.md
│   ├── screenshots/            # UI concept mockups & development screenshots
│   └── uml/                    # 5 PlantUML class & architecture diagrams (01–05)
├── data/                       # External JSON configuration (physics, contracts, factions, sectors)
├── src/
│   ├── BorealIceworks.Core/    # Pure simulation engine (zero UI dependencies, no system clock/Random)
│   └── BorealIceworks.UI2D/    # 2D pixel-art graphical client (Raylib-cs)
└── tests/
    └── BorealIceworks.Tests/   # Deterministic unit tests (xUnit)
    ```

---

## Getting Started

### Prerequisites
* **.NET SDK 11.0** or later

### Build & Run
```bash
# Restore dependencies and build the solution
dotnet build

# Run the 2D simulation client
dotnet run --project src/BorealIceworks.UI2D

# Run unit tests
dotnet test
```
