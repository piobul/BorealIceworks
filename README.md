# Boreal Iceworks
> *Keep the Core Cool. Keep the Route Open.*

A nuclear icebreaker reactor operator and Arctic logistics simulator built in C# with a 2D graphical interface (`Raylib-cs`).

---

## Overview

In **Boreal Iceworks**, you manage a private Arctic shipping company operating nuclear-powered icebreakers across privatized polar routes. The turn-based gameplay bridges two interconnected layers:

* **Reactor Engineering & Ship Power Grid:** Manage control rod insertion, primary and secondary coolant pumps, anti-freeze pipeline heaters, and electrical power allocation across propulsion, life support, radar/sonar, and external shore-power connections for remote polar stations.
* **Arctic Navigation, Economy & Fleet Management:** Fulfill contracts for three competing factions (*Oil Consortium*, *Transport League*, *Polar Institute*), break through dynamic ice cover under *Fog of War* measurement uncertainty, upgrade ship hulls in port, and hire AI captains as your fleet expands.

---

## Architecture & Design Patterns

The codebase follows **SOLID** principles, maintaining strict separation between the domain simulation engine (`BorealIceworks.Core`) and the presentation layer (`BorealIceworks.UI2D`):

* **State (`IReactorState` – Primary Pattern):** Encapsulates reactor physics and control interlocks across operational states (`ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, `ScramEmergencyState`).
* **Observer (`ISensorObserver`):** Decouples physical sensors (`TemperatureSensor`, `PressureSensor`, `RadiationSensor`) from the central `AlarmSystem` and telemetry HUD.
* **Facade (`SimulationFacade`):** Provides a single entry point for the 2D UI layer, hiding internal domain complexity.
* **Command (`IControlCommand`):** Supports turn-based command queueing, `Undo` before committing a turn, and post-voyage "Black Box" logging.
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
├── docs/                       # Design docs, course forms, and PlantUML diagrams
│   └── uml/
├── data/                       # External JSON configuration (contracts, factions, sectors)
├── src/
│   ├── BorealIceworks.Core/    # Core simulation engine (C# Class Library, zero UI dependencies)
│   └── BorealIceworks.UI2D/    # 2D graphical client (Raylib-cs)
└── tests/
    └── BorealIceworks.Tests/   # Unit tests (xUnit)
