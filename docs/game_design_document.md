# Game Design Document (GDD) – Boreal Iceworks
**Tagline:** *Keep the Core Cool. Keep the Route Open.*

---

## 1. Vision & Premise
The player serves as chief reactor operator and fleet manager of **Boreal Iceworks**, a private Arctic maritime logistics corporation operating nuclear-powered icebreakers along privatized polar routes. Running in real time with tactical active pause, the player balances reactor thermodynamics, severe polar weather, hull integrity, and priority-based electrical power distribution to fulfill Arctic contracts.

---

## 2. Core Gameplay Loop (Real-Time with Fixed Physics Timestep)
* **Time Scale & Units (D1, D2):** All simulation values use **SI units** (`s`, `MWt` / `MWe`, `°C`, `m`, `kg`, `MJ`). Default clock speed is `GameSecondsPerRealSecond = 60` (1 real minute at `1x` = 1 simulation hour), configurable in `data/physics.json`. Physics advances in fixed slices of `FixedStepSeconds = 1.0` simulation second via an accumulator capped at `MaxStepsPerUpdate = 20`.
* **Simulation Pace (`Pause [Space]`, `1x`, `2x`, `3x`):**
  * **Pause / Planning Mode (`Space`):** Nothing is added to the physics accumulator. Operator commands are placed into a pending queue and can be reverted via `Undo` before committing (`D5`).
  * **Running Mode (`1x` / `2x` / `3x`):** Pending commands commit on resume with simulation timestamps. Commands issued while running execute immediately and are logged with no `Undo`.
* **Coupled Cockpit & Slide-Out Drawers:**
  * **Reactor & Power Control Room (Base Screen):** Live pixel-art cutaway of Reactor Bay #1, reactor state badge, analog/digital gauges, control rod and pump sliders, anti-freeze heater toggle, guarded `EMERGENCY SCRAM`, priority power grid bars, alarm log, and crew repair teams.
  * **Pull-Down Arctic Navigation Chart (`TAB` / `M`):** Slides down from the top bulkhead. Features a pannable, zoomable sector grid, sector intelligence readout (`RadarFogOfWarProxy`), and active/passive radar scanning (*polar overview minimap deferred to Phase 2*).
  * **Pull-Up Weather & Contract Briefing (`C` / `W`):** Slides up from the bottom bulkhead. Displays ambient temperature (`°C`), wind speed (`m/s`), forecasts, pipeline freeze thresholds, active contract objectives, and remaining `deadlineSeconds`.

---

## 3. Core Mechanics & Systems

### 3.1 Nuclear Reactor & Cooling Physics
* **Fuel & Core (`ReactorCore`):** Supports `UraniumFuel` and high-output `MOXFuel`, generating `RadioactiveWaste` (activity and `halfLifeSeconds` tracked in SI units) unloaded in port.
* **Operational States (`IReactorState` – Primary Pattern):** `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState` govern thermal physics and physical interlocks. Requested state changes from alarms or `ControlRoom` are deferred until the start of the next fixed step (`D6`).
* **Xenon Poisoning (*Xenon Pit*):** Dropping reactor output rapidly after sustained high-power operation causes Xenon-135 buildup, temporarily limiting maximum thermal output (`MWt`) and risking core stall.
* **Cooling & Steam Loops:** Primary coolant loop (`PrimaryLoop`), steam generator (`SteamGenerator`), secondary steam loop (`SecondaryLoop`), condenser (`Condenser`), and emergency cooling (`EmergencyCoolingSystem` backed by a finite `waterReserveKg`).

### 3.2 Electrical Power Grid & Load Shedding (Composite Pattern – D9)
* **Unified Power Hierarchy (`IPowerConsumer`):** Single devices (`PropulsionMotor`, `AntiFreezeHeater`, `RadarSystem`) and grouped subsystems (`PowerSubsystemGroup`) share the same contract (`GetRequiredPowerMw()`, `AllocatePowerMw(availableMw)`, `Priority`).
* **Priority Shedding:** When total demand exceeds electrical output (`MWe`) from the generator, `ShipPowerGrid` cuts allocation starting from the lowest `Priority` consumer upwards—forcing real trade-offs between breaking thick ice, keeping pipelines thawed, and running active sonar.

### 3.3 Dynamic Arctic Weather & Environmental Hazards
* **Sub-Zero Temperatures & Blizzards:** Ambient temperatures (down to `-42°C`) and wind speed (`m/s`) accelerate pipeline heat loss, requiring active `AntiFreezeHeater` draw to prevent `FrozenLoopState`.
* **Hull Icing & Abrasion:** Blizzards increase hull icing and propulsion demand through pack ice.
* **Frazil Ice Condenser Clogging *(Phase 2)*:** Severe storms clog seawater condenser intakes, reducing cooling efficiency until a hot-water backflush is triggered.
* **Wake Refreezing *(Phase 2)*:** In convoy escort contracts, cleared channels refreeze proportionally to ambient temperature, penalizing icebreakers that pull too far ahead of escorted vessels.

### 3.4 Ice Terrain & Radar Fog of War
* **Terrain Types (`IIceTerrain`):** `YoungIce`, `MultiYearIce`, and `IceRidge`.
* **Radar Uncertainty (`RadarFogOfWarProxy`):** Unexplored sectors report estimated thickness (`m`) plus an uncertainty margin generated via the injected `IRandomSource` (`D3`). Active sonar scans or `SonarArrayDecorator` upgrades narrow this margin.

### 3.5 Factions & Mechanical Differences (Abstract Factory – D11)
Each faction provides a distinct contract type, reward/deadline profile, and nuclear fuel trade-off through `IFactionMissionFactory`:

| Faction | Contract Type | Reward & Deadline | Fuel Batch | Operational Trade-Off |
| :--- | :--- | :--- | :--- | :--- |
| **Oil Consortium** | `IcebreakingRouteContract` | High reward, tight `deadlineSeconds` | `MOXFuel` | More thermal power (`MWt`), more `RadioactiveWaste`, faster xenon buildup |
| **Transport League** | `ConvoyEscortContract` | Medium reward, moderate `deadlineSeconds` | Standard `UraniumFuel` | Wake-refreezing constraint *(Phase 2)* |
| **Polar Institute** | `StationPowerSupplyContract` | Lower reward, long `deadlineSeconds` | Low-enriched `UraniumFuel` | Lower operational risk and waste output |

### 3.6 Voyage End Conditions (`VoyageOutcome` – D8)
* **`InProgress`:** Active simulation continues.
* **`Completed`:** Contract objective met before any failure condition triggers.
* **`FailedMeltdown`:** Core temperature (`°C`) exceeds the critical threshold from `data/physics.json` for `N` consecutive simulation seconds.
* **`FailedHullLost`:** Hull integrity drops to `0`.
* **`FailedDeadline`:** Simulation elapsed time exceeds `deadlineSeconds`.

### 3.7 Single-Source Black Box Debrief (`ISimulationEventLog` – D4)
At voyage end, `SummaryScreen` reads the unified `ISimulationEventLog` (sensor alarms, committed operator commands, emergencies, and reactor state changes) to render the chronological timeline and compute the `A`–`F` safety rating.

---

## 4. Design Patterns Used (9 Total)
1. **State** *(Primary)* – `IReactorState`
2. **Observer** – `Sensor`, `ISensorObserver`, `AlarmSystem`, `BlackBoxLogger`
3. **Facade** – `SimulationFacade`
4. **Command** – `IControlCommand`, `CommandQueue`
5. **Decorator** – `IHull`, `HullDecorator`
6. **Proxy** – `IIceSectorData`, `RadarFogOfWarProxy`
7. **Strategy** – `IShipController`
8. **Abstract Factory** – `IFactionMissionFactory`
9. **Composite** – `IPowerConsumer`, `PowerSubsystemGroup`

---

## 5. MVP Scope Freeze (D12)
* **Stage-3 MVP (in scope):**
  * 1 icebreaker ship
  * 1 nuclear reactor with all 5 `IReactorState` modes
  * Manual player control (`ManualPlayerController`)
  * Playable `IcebreakingRouteContract`
  * Simplified Arctic sector grid map (pannable/zoomable)
* **Phase 2 (deferred — not designed for Stage 3):**
  * AI captains (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy`) and hiring
  * Frazil ice condenser clogging
  * Wake refreezing mechanics
  * Port market / trading hub
  * Polar overview minimap
  * Sound effects and audio alerts
