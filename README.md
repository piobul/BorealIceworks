# Boreal Iceworks
> *Keep the Core Cool. Keep the Route Open.*

A real-time (with tactical active pause) nuclear icebreaker reactor operator and Arctic logistics simulator built in C# with a 16-bit pixel-art 2D interface (`Raylib-cs`).

---

## Overview

In **Boreal Iceworks**, you manage a private Arctic shipping company operating nuclear-powered icebreakers across privatized polar routes. Gameplay runs in **real time with active pause (`Space`) and speed controls (`1x` / `2x` / `3x`)**, combining two tightly coupled layers:

* **Reactor Engineering & Ship Power Grid (Base Console):** Regulate control rod insertion, primary and secondary coolant pumps, anti-freeze pipeline heaters, condenser backflushing, and electrical power distribution across propulsion, auxiliary heating, radar/sonar, and shore-power connections for remote polar stations.
* **Interactive Arctic Navigation, Weather & Fleet Management:** Open the pull-down navigation chart (`TAB` / `M`) to pan, zoom, scan unknown ice sectors (*Fog of War*), and plot waypoints across a fine-grained polar grid. Pull up the environmental & contract drawer (`C` / `W`) to monitor blizzards, sub-zero temperatures, hull icing, and contract deadlines for three rival factions (*Oil Consortium*, *Transport League*, *Polar Institute*).

---

## Architecture & Design Patterns

The codebase follows **SOLID** principles, maintaining strict separation between the domain simulation engine (`BorealIceworks.Core`) and the presentation layer (`BorealIceworks.UI2D`):

* **State (`IReactorState` – Primary Pattern):** Encapsulates reactor physics and control interlocks across operational states (`ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, `ScramEmergencyState`).
* **Observer (`ISensorObserver`):** Decouples physical sensors (`TemperatureSensor`, `PressureSensor`, `RadiationSensor`) from the central `AlarmSystem` and telemetry HUD.
* **Facade (`SimulationFacade`):** Provides a single entry point (`Update(deltaTime)`, `QueueCommand`, `GetTelemetrySnapshot`) for the 2D UI layer.
* **Command (`IControlCommand`):** Supports tactical command queueing during active pause, `Undo` before committing, and timestamped post-voyage "Black Box" logging.
* **Decorator (`IHull` / `HullDecorator`):** Enables modular, layered hull upgrades (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`).
* **Proxy (`RadarFogOfWarProxy`):** Controls access to true ice thickness data (`RealIceSector`), simulating radar/sonar measurement error margins.
* **Strategy (`IShipController`):** Allows seamless switching between manual player control and autonomous AI captain behaviors.
* **Abstract Factory (`IFactionMissionFactory`):** Generates cohesive bundles of contracts and nuclear fuel batches (`UraniumFuel`, `MOXFuel`) tailored to each faction.

---

## Repository Structure

```text
BorealIceworks/
├── BorealIceworks.sln          # .NET solution file
├── README.md
├── docs/                       # Design docs, UI spec, concept screenshots, and PlantUML diagrams
│   ├── game_design_document.md
│   ├── tech_architecture_plan.md
│   ├── ui_design_spec.md
│   ├── screenshots/            # UI concept art & development screenshots
│   └── uml/                    # PlantUML architecture & class diagrams
├── data/                       # External JSON configuration (contracts, factions, sectors)
├── src/
│   ├── BorealIceworks.Core/    # Core simulation engine (C# Class Library, zero UI dependencies)
│   └── BorealIceworks.UI2D/    # 2D pixel-art graphical client (Raylib-cs)
└── tests/
    └── BorealIceworks.Tests/   # Unit tests (xUnit)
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
