# Boreal Iceworks
> *Keep the Core Cool. Keep the Route Open.*

A real-time (with tactical active pause and fixed physics timestep) nuclear icebreaker reactor operator and Arctic logistics simulator built in C# with a 16-bit pixel-art 2D interface (`Raylib-cs`).

---

## Overview

In **Boreal Iceworks**, you operate a nuclear-powered icebreaker for a private Arctic shipping company across privatized polar routes. Gameplay runs in **real time with active pause / planning mode (`Space`) and speed controls (`1x` / `2x` / `3x`)**, driven by a fixed-step physics accumulator (`FixedStepSeconds = 1.0`, `GameSecondsPerRealSecond = 60` by default):

* **Reactor Engineering & Ship Power Grid (Base Console):** Regulate control rod insertion, primary coolant pumps, anti-freeze pipeline heaters, and priority-based electrical power distribution (`Composite` pattern) across propulsion, heating, and radar/sonar.
* **Interactive Arctic Navigation & Weather Drawers:** Open the pull-down navigation chart (`TAB` / `M`) to pan, zoom, and inspect ice sectors under *Fog of War* uncertainty (`Proxy` pattern). Pull up the environmental and contract drawer (`C` / `W`) to monitor sub-zero temperatures, blizzards, hull icing, and contract deadlines in simulation seconds.

### MVP Scope Freeze (Stage 3 vs. Phase 2)
* **Stage-3 MVP (in scope):** 1 icebreaker ship, 1 nuclear reactor, manual player control, playable `IcebreakingRouteContract`, and a simplified Arctic grid map.
* **Phase 2 (deferred):** AI captains, frazil ice condenser clogging, wake refreezing, port market/trading, polar overview minimap, and audio/sound effects.

See [`docs/decisions.md`](docs/decisions.md) (D1–D12) for all recorded architectural decisions and plain-language rationale.

---

## Architecture & Design Patterns (9 Patterns)

The codebase follows **SOLID** principles with strict separation between the deterministic domain engine (`BorealIceworks.Core`) and the presentation layer (`BorealIceworks.UI2D`). All physical constants use **SI units** loaded from JSON (`data/physics.json`), randomness is injected via `IRandomSource`, and domain events flow into a single `ISimulationEventLog`.

1. **State (`IReactorState` – Primary Pattern):** Encapsulates reactor physics and control interlocks across `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState` (with deferred state transitions applied at the start of the next step).
2. **Observer (`ISensorObserver`):** Decouples physical sensors (`TemperatureSensor`, `PressureSensor`, `RadiationSensor`) from `AlarmSystem` and `BlackBoxLogger`, both recording to `ISimulationEventLog`.
3. **Facade (`SimulationFacade`):** Single entry point for the 2D UI (`Update(realDeltaSeconds)`, `QueueCommand`, `CommitPendingCommands`, `UndoLastPendingCommand`, `GetTelemetrySnapshot`, `GetVoyageOutcome`, `SaveGame`, `LoadGame`).
4. **Command (`IControlCommand` / `CommandQueue`):** Queues pending operator commands in pause/planning mode with `UndoLastPending()` before commit, and logs committed commands with timestamps for the Black Box debrief.
5. **Decorator (`IHull` / `HullDecorator`):** Modular, layered hull upgrades (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`).
6. **Proxy (`IIceSectorData` / `RadarFogOfWarProxy`):** Wraps `RealIceSector` to mask true ice thickness with seeded radar/sonar uncertainty margins.
7. **Strategy (`IShipController`):** Swaps cleanly between `ManualPlayerController` and AI captain strategies (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy` – Phase 2).
8. **Abstract Factory (`IFactionMissionFactory`):** Generates cohesive bundles of contracts and nuclear fuel batches (`UraniumFuel`, `MOXFuel`) tailored to each of the three factions (*Oil Consortium*, *Transport League*, *Polar Institute*).
9. **Composite (`IPowerConsumer` / `PowerSubsystemGroup`):** Unifies single electrical consumers (`PropulsionMotor`, `AntiFreezeHeater`, `RadarSystem`) and grouped subsystems so `ShipPowerGrid` sheds load from lowest priority upwards when demand exceeds available `MWe`.

---

## Repository Structure

```text
BorealIceworks/
├── BorealIceworks.sln          # .NET solution file
├── README.md
├── docs/                       # Design docs, ADRs, UI spec, screenshots, and PlantUML diagrams
│   ├── decisions.md            # Architecture decisions D1–D12 and naming unification table
│   ├── game_design_document.md # Core mechanics, faction differences, end states, MVP freeze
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
* **.NET SDK 8.0** or later

### Build & Run
```bash
# Restore dependencies and build the solution
dotnet build

# Run the 2D simulation client
dotnet run --project src/BorealIceworks.UI2D

# Run unit tests
dotnet test
```
