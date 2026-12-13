# Technical Architecture Plan – Boreal Iceworks

---

## 1. Module Separation (SOLID: SRP & DIP)
* **`BorealIceworks.Core` (C# Class Library):** Pure domain model, real-time thermodynamic/maritime simulation, economy, and JSON persistence. Zero references to `Raylib-cs` or UI types.
* **`BorealIceworks.UI2D` (Desktop 2D Client – `Raylib-cs`):** 16-bit pixel-art rendering, camera controls, slide-out drawers, and input handling. Interacts with the simulation strictly through `SimulationFacade`.
* **`BorealIceworks.Tests` (xUnit):** Automated unit tests verifying reactor state transitions, thermal balance, xenon poisoning, power allocation, and command undo/logging.

---

## 2. Design Patterns Overview
1. **State (`IReactorState` – Primary Pattern):** Encapsulates reactor physics (`UpdatePhysics(reactor, context)`) and control interlocks across `ColdShutdownState`, `NormalOperationState`, `OverheatingAlertState`, `FrozenLoopState`, and `ScramEmergencyState`.
2. **Observer (`ISensorObserver`):** `Sensor` subclasses (`TemperatureSensor`, `PressureSensor`, `RadiationSensor`) notify `AlarmSystem` and HUD telemetry subscribers whenever thresholds are breached.
3. **Facade (`SimulationFacade`):** Exposes clean methods (`Update(deltaTime)`, `QueueCommand`, `UndoLastCommand`, `GetTelemetrySnapshot`, `SaveGame`, `LoadGame`) to `BorealIceworks.UI2D`.
4. **Command (`IControlCommand` + `CommandQueue`):** Queues operator actions during tactical pause, supports `Undo`, and records timestamped entries for the post-voyage Black Box report.
5. **Decorator (`IHull` / `HullDecorator`):** Composes modular ship upgrades (`ReinforcedBowDecorator`, `ThermalInsulationDecorator`, `SonarArrayDecorator`) around `StandardHull`.
6. **Proxy (`RadarFogOfWarProxy`):** Wraps `RealIceSector` to mask true ice thickness with radar precision uncertainty until scanned or traversed.
7. **Strategy (`IShipController`):** Swaps between `ManualPlayerController` and AI captain behaviors (`CautiousAICaptainStrategy`, `AggressiveAICaptainStrategy`).
8. **Abstract Factory (`IFactionMissionFactory`):** Produces faction-aligned contract and nuclear fuel batches (`OilConsortiumFactory`, `TransportLeagueFactory`, `PolarInstituteFactory`).

---

## 3. Interactive Map & Pixel-Art Rendering Pipeline (`BorealIceworks.UI2D`)

### 3.1 Crisp 16-Bit Pixel-Art Scaling
* The UI renders to a fixed logical `RenderTexture2D` (e.g., `640×360` or `960×540`) configured with `TextureFilter.Point` (nearest-neighbor filtering), then scales cleanly to the desktop window (`1280×720` or `1920×1080`) without blurring pixel edges.

### 3.2 Pannable & Zoomable Arctic Navigation Chart
The top pull-down navigation drawer embeds an interactive 2D sector map powered by `Raylib.Camera2D`:
* **Viewport Clipping (`BeginScissorMode`):** Restricts map rendering strictly to the inner chart frame so panned/zoomed sectors never overlap the surrounding bulkhead UI or bottom reactor strip.
* **Drag-Panning & Keyboard Scroll:** Holding `Right Mouse Button` or `Middle Mouse Button` updates `camera.Target -= Raylib.GetMouseDelta() / camera.Zoom` (clamped to Arctic map bounds); `WASD` / Arrow keys provide smooth keyboard panning.
* **Cursor-Centered Zoom (`GetScreenToWorld2D`):** `Raylib.GetMouseWheelMove()` adjusts `camera.Zoom` (`0.75x` to `2.5x`) anchored at the mouse cursor's world coordinate.
* **Sector Selection & Waypoint Plotting:** Left-clicking converts screen coordinates via `Raylib.GetScreenToWorld2D(mousePos, camera)` to grid indices `(col, row)`, displaying `RadarFogOfWarProxy` intel in the left dossier, triggering active sonar scans, or appending navigation waypoints.
* **Synchronized Polar Overview Minimap:** Draws a miniature Arctic projection in the top-right panel with a live bounding box reflecting the `Camera2D` viewport; clicking anywhere on the minimap immediately centers `camera.Target` on that region.
