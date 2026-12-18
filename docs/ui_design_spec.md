# UI & UX Design Specification – Boreal Iceworks

---

## 1. Visual Direction
* **Aesthetic:** 16-bit industrial pixel art inspired by *FTL: Faster Than Light*, *Barotrauma*, and *Stardew Valley*—contrasting cold Arctic blues and phosphor radar greens with warm brass/steel reactor instrumentation.
* **Concept Art & Screenshots:** Visual mockups live in [`docs/screenshots/`](screenshots/). Mockups depict the full vision including items marked **Phase 2** below (D12).
* **Data Contract:** Every screen reads exclusively from immutable `ShipTelemetryDto` snapshots, `ISimulationEventLog`, and `VoyageOutcome` exposed by `SimulationFacade`. All displayed physical values use SI units (`s`, `MWt`/`MWe`, `°C`, `m`, `kg`, `m/s`, `MJ`).

---

## 2. Screen Flow & Slide-Out Drawers

1. **Main Menu (`MainMenuScreen`):** Title emblem (*Boreal Iceworks – Keep the Core Cool. Keep the Route Open.*), `New Company`, `Resume Voyage`, `Fleet Archive`, `Settings`, and `Quit`.
2. **Port Headquarters (`PortScreen`):** Contract selection (`IcebreakingRouteContract` in Stage-3 MVP), drydock hull upgrades (`HullDecorator`), Uranium/MOX fuel loading, and waste disposal. *(Port market trading and AI captain hiring are deferred to Phase 2 per D12.)*
3. **Active Voyage – Reactor & Power Control Room (Primary Live Screen):**
   * **Left Viewport:** Live pixel-art cross-section of Reactor Bay #1 (core glow intensity, steam vents, and crew status driven by live telemetry).
   * **Center Console:** Reactor state badge (`IReactorState`), gauges (Core Temp `°C`, Pressure, Turbine RPM, Steam Output, Radioactive Waste), Xenon Poisoning bar, sliders for Control Rod Insertion and Primary Pump Flow, Anti-Freeze Heater toggle, and guarded `EMERGENCY SCRAM` button.
   * **Right Panel:** `ShipPowerGrid` (`Composite`) allocation bars showing demand vs. delivered `MWe` and priority shedding indicators across `PropulsionMotor`, `AntiFreezeHeater`, and `RadarSystem`.
   * **Bottom Strip:** Real-time `Alarm Log` (backed by `ISimulationEventLog`), `Crew Teams` status/assignment, pace controls (`Pause [Space]` = planning mode, `1x`, `2x`, `3x`), `Undo`, and `Commit Action`.
4. **Top Pull-Down Drawer (`TAB` / `M`) – Interactive Arctic Navigation Chart:**
   * Slides down over the upper console while keeping a compact reactor status and `SCRAM` strip visible at the bottom.
   * Contains the interactive `Camera2D` pannable/zoomable grid map, `Sector Intelligence` readout (`RadarFogOfWarProxy`), and `Radar Scanner`. *(The Polar Overview minimap is deferred to Phase 2 per D12.)*
5. **Bottom Pull-Up Drawer (`C` / `W`) – Weather Briefing & Active Contract:**
   * Slides up from the lower bulkhead without hiding the reactor gauges.
   * Left side: ambient temperature (`°C`), blizzard wind speed (`m/s`), visibility (`m`), pipeline freeze threshold graph, and weather warnings. *(Frazil ice and wake-refreezing indicators are deferred to Phase 2 per D12.)*
   * Right side: active contract dossier, objectives checklist, remaining `deadlineSeconds` countdown, and rewards.
6. **Voyage Black Box Debrief (`SummaryScreen`):** Driven by `VoyageOutcome` (`Completed`, `FailedMeltdown`, `FailedHullLost`, `FailedDeadline`) and `ISimulationEventLog`. Displays financial balance, fuel consumed (`kg`), waste generated (`kg`), chronological command/event timeline, and safety rating (`A`–`F`).

---

## 3. Command & Pause Behavior (D5)
* **Pause (`Space`) = Planning Mode:** Physics accumulation stops (`accumulatorSeconds` does not grow). Adjusting sliders, toggles, or buttons appends `IControlCommand` items to the pending list via `CommandQueue.Enqueue(cmd)` without changing live reactor values yet.
* **Undo (`Ctrl + Z`):** Calls `CommandQueue.UndoLastPending()` to discard the most recently queued pending command. Has no effect on already-committed commands.
* **Commit Action (or Resume):** Calls `CommandQueue.CommitPending(simTimeSeconds)`, applying queued commands in order and stamping each entry in `executedHistory` and `ISimulationEventLog`.
* **Running Mode (`1x` / `2x` / `3x`):** Commands execute immediately, are written to `executedHistory` and `ISimulationEventLog`, and cannot be undone.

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
| `Ctrl + Z` | Undo Last Pending Command (Planning Mode Only) |
