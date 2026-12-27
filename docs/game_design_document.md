# Game Design Document (GDD) – Boreal Iceworks
**Tagline:** *Keep the Core Cool. Keep the Route Open.*

---

## 1. Vision & Premise
The player serves as chief reactor operator and fleet manager of **Boreal Iceworks**, a private Arctic maritime logistics corporation operating nuclear-powered icebreakers along privatized polar routes. Running in real time with tactical active pause, the player balances reactor thermodynamics, severe polar weather, hull integrity, and priority-based electrical power distribution to fulfill Arctic contracts.

---

## 2. Core Gameplay Loop (Real-Time with Fixed Physics Timestep)
* **Time Scale & Units (D1, D2):** All simulation values use **coherent SI-based units** (`s`, `MWt` / `MWe`, `°C`, `m`, `kg`, `MJ`). `GameSecondsPerRealSecond` is a JSON parameter (default `60`, tutorial e.g. `120`). Balance guideline: pipeline freezing time in `data/physics.json` is on the order of 30–60 simulation minutes so `1x` gives the player several seconds of real time to react. Physics advances in fixed slices of `FixedStepSeconds = 1.0` simulation second via an accumulator capped at `MaxStepsPerUpdate = 20`.
* **Simulation Pace (`Pause [Space]`, `1x`, `2x`, `3x`):**
  * **Pause / Planning Mode (`Space`):** Nothing is added to the physics accumulator. Operator commands are placed into a pending list via `CommandQueue.Enqueue(cmd)` and the last pending command can be dropped via `UndoLastPending()` before committing (`D5`). Operator SCRAM bypasses planning via `SimulationFacade.TriggerScram()` (`EnqueueImmediate`) and is never undoable.
  * **Running Mode (`1x` / `2x` / `3x`):** Pending commands commit on resume and execute in `Step` stage 1 with simulation timestamps. Commands issued while running commit immediately (`Enqueue` + `CommitPending`) and execute at the next tick. Already-executed physics cannot be undone.
* **Coupled Cockpit & Slide-Out Drawers:**
  * **Reactor & Power Control Room (Base Screen):** Live pixel-art cutaway of Reactor Bay #1, reactor state badge, analog/digital gauges, control rod and pump sliders, anti-freeze heater toggle, always-enabled `EMERGENCY SCRAM`, priority power grid bars, alarm log, and crew repair teams.
  * **Pull-Down Arctic Navigation Chart (`TAB` / `M`):** Slides down from the top bulkhead. Features a pannable, zoomable sector grid, sector intelligence readout (`RadarFogOfWarProxy`), predefined `Route`, speed control, and active sonar scanning (`TriggerSonarScanCommand`). *(Player-drawn waypoints and polar overview minimap deferred to Phase 2.)*
  * **Pull-Up Weather & Contract Briefing (`C` / `W`):** Slides up from the bottom bulkhead. Displays ambient temperature (`°C`), wind speed (`m/s`), forecasts, pipeline freeze thresholds, active contract objectives, and remaining `deadlineSeconds` in simulation seconds.

---

## 3. Core Mechanics & Systems

### 3.1 Nuclear Reactor & `ReactorPlant` Aggregate
* **Fuel & Core (`ReactorCore`):** Supports `UraniumFuel` and high-output `MOXFuel`, generating `RadioactiveWaste` (activity and `halfLifeSeconds` tracked in coherent SI-based units).
* **Operational States (`IReactorState` – Primary Pattern, D20):** `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState` govern thermal physics, `SafetyPriority`, `AcceptsTransitionTo`, and physical interlocks. Requested state changes from sensors, `ControlRoom`, or states are deferred via `pendingState` until stage 0 of the next fixed step; operator SCRAM (`TriggerScramCommand`) executes immediately in stage 1 and clears `pendingState`. `ScramEmergencyState` is latched and exits only to `ColdShutdownState` when recovery hysteresis conditions are met.
* **Xenon Poisoning (*Xenon Pit*):** Dropping reactor output rapidly after sustained high-power operation causes Xenon-135 buildup, temporarily limiting maximum thermal output (`MWt`) and risking core stall.
* **Cooling & Steam Loops (`ReactorPlant` – D13):** Owns `Reactor`, `PrimaryLoop`, `SteamGenerator`, `SecondaryLoop`, `Turbine`, `Condenser`, `Generator`, `ShipPowerGrid`, `EmergencyCoolingSystem` (finite `waterReserveKg`), and `AntiFreezeHeater`.

### 3.2 Electrical Power Grid & Load Shedding (Composite Pattern – D9)
* **Unified Power Hierarchy (`IPowerConsumer`):** Single devices (`PropulsionMotor`, `AntiFreezeHeater`, `RadarSystem`) and grouped subsystems (`PowerSubsystemGroup`) share the same contract (`GetRequiredPowerMw()`, `AllocatePowerMw(availableMw)`, `Priority`).
* **Leaf-Level Priority Shedding:** When total demand exceeds electrical output (`MWe`) from the generator, `ShipPowerGrid` flattens the tree to leaf consumers and sheds load starting from the lowest leaf `Priority` upwards (`PowerSubsystemGroup.Priority` is not used for shedding). `AntiFreezeHeater` warming effectiveness scales proportionally to `allocatedPowerMw / requiredPowerMw`.

### 3.3 Dynamic Arctic Weather & Environmental Hazards
* **Sub-Zero Temperatures & Blizzards:** Ambient temperatures (down to `-42°C`) and wind speed (`m/s`) accelerate pipeline heat loss, requiring active `AntiFreezeHeater` draw to prevent `FrozenLoopState`.
* **Frazil Ice Condenser Clogging *(Phase 2)*:** Severe storms clog seawater condenser intakes, reducing cooling efficiency until a hot-water backflush is triggered.
* **Wake Refreezing *(Phase 2)*:** In convoy escort contracts, cleared channels refreeze proportionally to ambient temperature (`WeatherState.GetWakeRefreezeRate()`).
* **Hull Icing *(Phase 2)*:** No physical model in Stage-3 MVP (deferred per D12).

### 3.4 Ice Terrain, Navigation & Deterministic Fog of War (D14, D16)
* **Terrain Types (`IIceTerrain`):** `YoungIce`, `MultiYearIce`, `IceRidge`, and `UnknownIceTerrain` (conservative null-object returned before a sector is explored).
* **Navigation (`Route` & `NavigationState`):** Stage-3 MVP uses a predefined `Route` per contract. Players issue `SetTargetSpeedCommand`, `TriggerSonarScanCommand`, and `TriggerScramCommand`. Player-drawn waypoints are Phase 2 and populate the same `Route`.
* **Radar Uncertainty (`RadarFogOfWarProxy`):** Samples radar noise once at scan/exploration via `IRandomSource` and caches it so getters and UI rendering never advance the RNG stream. Physics (`Step` stage 5) always uses `RealIceSector`.

### 3.5 Emergencies & Repair Teams (D15)
Active emergencies tick every simulation step (`Tick(fixedDtSeconds)`) and can escalate until `IsResolved` becomes `true` through a `RepairTeam`:
* **`FrozenValvesEvent` (MVP):** Ice blockage builds in valves/lines, impeding coolant/steam flow until cleared.
* **`SensorMalfunctionEvent` (MVP):** Targets a specific sensor by ID, degrading or skewing readings until repaired.
* **`SecondaryLoopLeak` *(Phase 2)*:** Deferred beyond Stage-3 MVP.

### 3.6 Factions & Mechanical Differences (Abstract Factory – D11)
Each faction provides a distinct contract type/variant, reward/deadline profile, and nuclear fuel trade-off through `IFactionMissionFactory`:

| Faction | Contract Type | Reward & Deadline | Fuel Batch | Operational Trade-Off |
| :--- | :--- | :--- | :--- | :--- |
| **Oil Consortium *(MVP)*** | `IcebreakingRouteContract` | High reward, tight `deadlineSeconds` | `MOXFuel` | More thermal power (`MWt`), more `RadioactiveWaste`, faster xenon buildup |
| **Polar Institute *(MVP)*** | `IcebreakingRouteContract` *(variant; `StationPowerSupplyContract` is Phase 2: arrive, stay N hours, return)* | Lower reward, longer `deadlineSeconds` | Low-enriched `UraniumFuel` | Lower operational risk and waste output |
| **Transport League *(Phase 2)*** | `ConvoyEscortContract` | Medium reward, moderate `deadlineSeconds` | Standard `UraniumFuel` | Wake-refreezing constraint *(Phase 2)* |

### 3.7 Voyage End Conditions (`VoyageOutcome` – D8)
* **`InProgress`:** Active simulation continues.
* **`Completed`:** Contract objective met before any failure condition triggers.
* **`FailedMeltdown`:** Core temperature (`°C`) exceeds the critical threshold from `data/physics.json` for `N` consecutive simulation seconds (tracked by `VoyageOutcomeEvaluator`, unaffected by reactor state changes).
* **`FailedHullLost`:** Hull integrity ratio drops to `0`.
* **`FailedDeadline`:** `Contract.IsFailed(progress)` triggers because elapsed simulation time exceeds `deadlineSeconds`.

### 3.8 Single-Source Black Box Debrief (`ISimulationEventLog` – D4)
At voyage end, `SummaryScreen` reads the unified `ISimulationEventLog` (edge-triggered alarms, commands, emergencies, navigation events, and reactor state changes) to render the chronological timeline and compute the `A`–`F` safety rating.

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
  * 1 icebreaker ship with `ReactorPlant` aggregate
  * 1 nuclear reactor with all 5 `IReactorState` modes and unified D20 SCRAM
  * Manual player control (`ManualPlayerController`)
  * Playable `IcebreakingRouteContract` (*Oil Consortium* with `MOXFuel` and *Polar Institute* with low-enriched `UraniumFuel`)
  * Predefined `Route` with speed, sonar, and SCRAM commands
  * MVP emergencies (`FrozenValvesEvent`, `SensorMalfunctionEvent`) and `RepairTeam`
  * Pre-voyage Loadout screen (no market/hiring)
  * Simplified Arctic sector grid map (pannable/zoomable)
* **Phase 2 (deferred — not designed for Stage 3):**
  * AI captains (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy`), narrowing `IShipController.DecideActions` parameter from `IcebreakerShip` to a read-only ship view, `HiredCaptain`, and hiring
  * Player-drawn waypoints
  * `ConvoyEscortContract`, `StationPowerSupplyContract`, and `SecondaryLoopLeak`
  * Frazil ice condenser clogging, wake refreezing, and hull icing
  * Port market / trading hub and `Fleet Archive`
  * Polar overview minimap
  * Sound effects and audio alerts
