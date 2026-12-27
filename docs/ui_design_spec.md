# UI & UX Design Specification – Boreal Iceworks

---

## 1. Visual Direction
* **Aesthetic:** 16-bit industrial pixel art inspired by *FTL: Faster Than Light*, *Barotrauma*, and *Stardew Valley*—contrasting cold Arctic blues and phosphor radar greens with warm brass/steel reactor instrumentation.
* **Concept Art & Screenshots:** Visual mockups live in [`docs/screenshots/`](screenshots/). Mockups depict the full vision including items marked **Phase 2** below (D12).
* **Data Contract:** Every screen reads exclusively from immutable DTO snapshots (`ShipTelemetryDto`, `SectorIntelDto`, `WeatherDto`, `ContractDto`, `PlannedControlsDto`), `ISimulationEventLog` (via `SimulationFacade.GetEvents()`), and `VoyageOutcome` exposed by `SimulationFacade`. All displayed physical values use coherent SI-based units (`s`, `MWt`/`MWe`, `°C`, `m`, `kg`, `m/s`, `MJ`).

---

## 2. Screen Flow & Slide-Out Drawers

1. **Main Menu (`MainMenuScreen`):** Title emblem (*Boreal Iceworks – Keep the Core Cool. Keep the Route Open.*), `New Company`, `Resume Voyage`, `Fleet Archive` *(Phase 2 – locked)*, `Settings`, and `Quit`.
2. **Pre-Voyage Loadout Screen (`LoadoutScreen` – D18):** Replaces the full port screen in Stage-3 MVP. Pick faction/contract (**Oil Consortium** with `MOXFuel` or **Polar Institute** with low-enriched `UraniumFuel`, both playable in MVP via `IcebreakingRouteContract`; **Transport League** shown as locked / Phase 2) and bolt on hull upgrades (`HullDecorator`). *(No port market trading or captain hiring in MVP.)*
3. **Active Voyage – Reactor & Power Control Room (Primary Live Screen):**
   * **Left Viewport:** Live pixel-art cross-section of Reactor Bay #1 (core glow intensity, steam vents, and crew status driven by live telemetry).
   * **Center Console:** Reactor state badge (`IReactorState`), gauges (Core Temp `°C`, Pressure, Turbine RPM, Steam Output, Radioactive Waste), Xenon Poisoning bar, sliders for Control Rod Insertion and Primary Pump Flow (creating **one** command on mouse release per D5; showing planned values via `GetPlannedValues()` while planning), Anti-Freeze Heater toggle, and an always-enabled `EMERGENCY SCRAM` button (active in pause and running modes; never undoable; `Ctrl+Z` does not affect it).
   * **Right Panel:** `ShipPowerGrid` (`Composite`) allocation bars showing demand vs. delivered `MWe` (`PowerDistribution`) and leaf-level priority shedding indicators across `PropulsionMotor`, `AntiFreezeHeater`, and `RadarSystem`.
   * **Bottom Strip:** Real-time `Alarm Log` (backed by `ISimulationEventLog`), `Crew Teams` status/assignment, pace controls (`Pause [Space]` = planning mode, `1x`, `2x`, `3x`), `Undo`, and `Commit Action`.
4. **Top Pull-Down Drawer (`TAB` / `M`) – Interactive Arctic Navigation Chart:**
   * Slides down over the upper console while keeping a compact reactor status and `SCRAM` strip visible at the bottom.
   * Contains the interactive `Camera2D` pannable/zoomable grid map, predefined `Route`, `Target Speed` control (`SetTargetSpeedCommand`), `Sector Intelligence` readout (`SectorIntelDto` from `RadarFogOfWarProxy`), and `Radar Scanner` (`TriggerSonarScanCommand`). *(Player-drawn waypoints and Polar Overview minimap deferred to Phase 2 per D12.)*
5. **Bottom Pull-Up Drawer (`C` / `W`) – Weather Briefing & Active Contract:**
   * Slides up from the lower bulkhead without hiding the reactor gauges.
   * Left side: ambient temperature (`°C`), blizzard wind speed (`m/s`), pipeline freeze threshold graph, and weather warnings (`WeatherDto`). *(Frazil ice, hull icing, and wake-refreezing indicators are deferred to Phase 2 per D12.)*
   * Right side: active contract dossier (`ContractDto`), objectives checklist, remaining `deadlineSeconds` countdown, and rewards.
6. **Voyage Black Box Debrief (`SummaryScreen`):** Driven by `VoyageOutcome` (`Completed`, `FailedMeltdown`, `FailedHullLost`, `FailedDeadline`) and `ISimulationEventLog`. Displays financial balance, fuel consumed (`kg`), waste generated (`kg`), chronological event/command timeline, and safety rating (`A`–`F`).

---

## 3. Command & Pause Behavior (D5, D20)
* **Pause (`Space`) = Planning Mode:** Physics accumulation stops (`accumulatorSeconds` does not grow). Adjusting sliders (one command on mouse release), toggles, or buttons appends `IControlCommand` items to the pending list via `CommandQueue.Enqueue(cmd)` without changing live reactor values yet. Sliders display planned values from `SimulationFacade.GetPlannedValues()`.
* **Undo (`Ctrl + Z`):** Calls `CommandQueue.UndoLastPending()` to discard the most recently queued pending command in planning mode only. Has no effect once committed, and never affects `TriggerScramCommand`.
* **Commit Action (or Resume):** Calls `CommandQueue.CommitPending()`, moving all pending commands into the committed buffer so they execute in `Step` stage 1 of the next tick and log to `ISimulationEventLog` (category `Command`).
* **Operator SCRAM (`SimulationFacade.TriggerScram()`):** Always active (in pause and running modes). Calls `CommandQueue.EnqueueImmediate(new TriggerScramCommand(...))` directly into the committed buffer without touching pending commands; executes in stage 1 of the first step after resume (or next tick if running) and is never undoable. While paused with a SCRAM waiting in the committed buffer, the UI displays `"SCRAM queued"` using `ShipTelemetryDto.ScramQueued`.
* **Running Mode (`1x` / `2x` / `3x`):** `SimulationFacade.QueueCommand` calls `Enqueue` + `CommitPending` immediately. Commands execute in `Step` stage 1, log to `ISimulationEventLog`, and cannot be undone.

---

## 4. Keyboard Shortcuts
| Key | Action |
| :--- | :--- |
| `Space` | Toggle Active Pause / Planning Mode |
| `1` / `2` / `3` | Set Simulation Speed (`1x` / `2x` / `3x`) |
| `Tab` or `M` | Toggle Top Pull-Down Arctic Navigation Map |
| `C` or `W` | Toggle Bottom Pull-Up Weather & Contract Drawer |
| `Right / Middle Drag` | Pan Arctic Navigation Map (`Camera2D`) |
| `Mouse Wheel` | Zoom Arctic Navigation Map |
| `Ctrl + Z` | Undo Last Pending Command (Planning Mode Only; never affects SCRAM) |
