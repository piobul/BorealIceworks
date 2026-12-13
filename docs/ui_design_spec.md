# UI & UX Design Specification – Boreal Iceworks

---

## 1. Visual Direction
* **Aesthetic:** 16-bit industrial pixel art inspired by *FTL: Faster Than Light*, *Barotrauma*, and *Stardew Valley*—contrasting cold Arctic blues and phosphor radar greens with warm brass/steel reactor instrumentation.
* **Concept Art & Screenshots:** Visual mockups are stored in [`docs/screenshots/`](screenshots/).

---

## 2. Screen Flow & Slide-Out Drawers

1. **Main Menu (`MainMenuScreen`):** Title emblem (*Boreal Iceworks – Keep the Core Cool. Keep the Route Open.*), `New Company`, `Resume Voyage`, `Fleet Archive`, `Settings`, and `Quit`.
2. **Port Headquarters (`PortScreen`):** Contract board (3 factions), drydock ship cutaway with modular hull upgrade slots (`Decorator`), Uranium/MOX fuel market, radioactive waste disposal, and AI captain hiring.
3. **Active Voyage – Reactor & Power Control Room (Primary Live Screen):**
   * **Left Viewport:** Live pixel-art cross-section of Reactor Bay #1 (core glow intensity, steam vents, and crew animations reflect live state).
   * **Center Console:** Reactor state badge (`IReactorState`), analog dials (Core Temp, Pressure, Turbine RPM, Steam Output, Radioactive Waste), Xenon Poisoning bar, sliders for Control Rod Insertion & Primary Pump Flow, Anti-Freeze Heater toggle, and guarded `EMERGENCY SCRAM` button.
   * **Right Panel:** `Ship Power Grid` allocation bars (Propulsion, Auxiliary & Heating, Shore Power Link, Battery Reserve).
   * **Bottom Strip:** Real-time `Alarm Log`, `Crew Teams` status/assignment, time controls (`Pause [Space]`, `1x`, `2x`, `3x`), `Undo`, and `Commit Action`.
4. **Top Pull-Down Drawer (`TAB` / `M`) – Interactive Arctic Navigation Chart:**
   * Slides smoothly over the upper console while keeping a compact reactor status & `SCRAM` strip visible at the bottom.
   * Contains the interactive `Camera2D` pannable/zoomable grid map, `Sector Intelligence` readout (`RadarFogOfWarProxy`), `Arctic Polar Overview` minimap, and `Radar Scanner`.
5. **Bottom Pull-Up Drawer (`C` / `W`) – Weather Briefing & Active Contract:**
   * Slides up from the lower bulkhead without obscuring the reactor gauges.
   * Left side: ambient temperature (`°C`), blizzard wind speed, visibility, atmospheric pressure, ice refreezing rate, pipeline freeze threshold graph, and weather impact warnings.
   * Right side: active contract dossier, objectives checklist, deadline countdown, and financial/reputation rewards.
6. **Voyage Black Box Debrief (`SummaryScreen`):** Post-mission performance breakdown, net financial balance, faction reputation updates, chronological command log timeline, and overall safety grade.

---

## 3. Keyboard Shortcuts
| Key | Action |
| :--- | :--- |
| `Space` | Toggle Tactical Active Pause |
| `1` / `2` / `3` | Set Simulation Speed (`1x` / `2x` / `3x`) |
| `Tab` or `M` | Toggle Top Pull-Down Arctic Navigation Map |
| `C` or `W` | Toggle Bottom Pull-Up Weather & Contract Drawer |
| `Right / Middle Drag` | Pan Arctic Navigation Map (`Camera2D`) |
| `Mouse Wheel` | Zoom Arctic Navigation Map |
| `Ctrl + Z` | Undo Last Queued Command |
