# Game Design Document (GDD) – Boreal Iceworks
**Tagline:** *Keep the Core Cool. Keep the Route Open.*

---

## 1. Vision & Premise
The player takes on the role of chief operator and fleet manager of **Boreal Iceworks**, a private Arctic maritime logistics corporation operating nuclear-powered icebreakers along privatized polar shipping lanes. Operating in real time with tactical active pause, the player must balance reactor thermodynamics, severe polar weather, hull integrity, and power distribution to clear shipping routes, escort convoys, and supply power to remote polar stations.

---

## 2. Core Gameplay Loop (Real-Time with Active Pause)
* **Simulation Pace (`Pause [Space]`, `1x`, `2x`, `3x`):** Time advances continuously via `deltaTime`. Players can speed up routine transit (`2x`/`3x`) or trigger tactical pause (`Space`) during emergencies, reactor transients, or heavy ice ridges to queue multiple adjustments (`Command` pattern) and inspect telemetry before resuming.
* **Coupled Cockpit & Navigation:**
  * **Reactor & Power Control Room (Base Screen):** Displays a live pixel-art cutaway of the reactor bay alongside analog/digital gauges, control rod & pump sliders, anti-freeze heater toggles, emergency `SCRAM`, power grid allocation bars, alarm logs, and crew repair team assignments.
  * **Pull-Down Arctic Navigation Chart (`TAB` / `M`):** Slides down from the top bulkhead. Features a pannable, zoomable fine-grid sector map, an *Arctic Polar Overview* minimap, active/passive radar *Fog of War* scanning, and multi-waypoint route plotting.
  * **Pull-Up Weather & Contract Briefing (`C` / `W`):** Slides up from the bottom console. Displays real-time weather telemetry, 6-hour forecasts, pipeline freeze thresholds, and active contract objectives/deadlines.

---

## 3. Core Mechanics & Systems

### 3.1 Nuclear Reactor & Cooling Physics
* **Fuel & Core (`ReactorCore`):** Supports standard `UraniumFuel` and high-output `MOXFuel`, generating radioactive waste (`RadioactiveWaste`) that must be unloaded and disposed of in port.
* **Operational States (`IReactorState`):** `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState` govern thermal calculations and physical interlocks.
* **Xenon Poisoning (*Xenon Pit*):** Dropping reactor output rapidly after sustained high-power icebreaking causes Xenon-135 buildup, temporarily capping maximum thermal output and risking core stall.
* **Cooling & Steam Loops:** Primary coolant loop, steam generator, secondary steam loop, condenser, and an emergency water-reserve cooling system.

### 3.2 Dynamic Arctic Weather & Environmental Hazards
* **Sub-Zero Temperature & Blizzards:** Ambient temperatures (down to `-42°C`) and high winds accelerate heat loss in secondary pipelines, requiring active `AntiFreezeHeater` power draw to prevent `FrozenLoopState`.
* **Hull Icing & Abrasion:** Blizzards increase hull icing and fuel/power demand during icebreaking.
* **Frazil Ice Condenser Clogging:** During severe storms, ice crystals can clog seawater condenser intakes, reducing cooling efficiency until a hot-water *Backflush* is triggered.
* **Wake Refreezing:** In convoy escort contracts, cleared ice channels refreeze behind the icebreaker proportionally to ambient temperature—moving too fast leaves escorted vessels trapped in pack ice.

### 3.3 Ice Terrain & Radar Fog of War
* **Terrain Types:** `YoungIce`, `MultiYearIce`, and `IceRidge` (requiring high propulsion power or *Back & Ram* maneuvers).
* **Radar Uncertainty (`RadarFogOfWarProxy`):** Unexplored sectors report estimated ice thickness with an uncertainty margin (`±m`). Players can spend electrical power on active sonar pulses or install `SonarArrayDecorator` upgrades to sharpen sector intelligence.

### 3.4 Factions, Contracts & Fleet Progression
* **Three Competing Factions:** **Oil Consortium**, **Transport League**, and **Polar Institute**, each offering specialized contracts (route clearing, convoy escort, station shore-power supply) and faction reputation rewards.
* **Port Drydock & Upgrades:** Repair hull damage, refuel, dispose of spent fuel rods, install layered hull upgrades (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`), purchase additional icebreakers, and hire AI captains (`Cautious` or `Aggressive` strategies).
* **Post-Voyage "Black Box" Debrief:** Displays net profit, faction standing changes, fuel consumed, incidents resolved, a timeline chart of player commands, and an overall safety rating (`A`–`F`).
