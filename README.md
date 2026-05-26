# XR Real-Time Environmental Monitoring Dashboard (Unity XR)

> **Machine Test Submission** for **Unity Developer Role** at **Edgeforce Solutions**  
> Domain alignment: XR simulations, real-time monitoring, telemetry visualization, immersive operations dashboards.

## 1. Project Title
**XR Real-Time Environmental Monitoring Dashboard**

## 2. Overview
This repository contains a Unity XR monitoring application that visualizes live environmental telemetry in a world-space dashboard. The system is built with an event-driven architecture and optimized for XR interactions using OpenXR + XR Interaction Toolkit.

The current production branch focuses on:
- Real-time weather telemetry
- Real-time air quality telemetry
- Threshold-based alert generation
- World-space UI interaction in XR

This implementation is centered in **`Assets/Scenes/Demo.unity`** and custom runtime code under **`Assets/Scripts`**.

## 3. Features
### Implemented
- OpenWeather **Current Weather** integration (`/data/2.5/weather`)
- OpenWeather **Air Pollution** integration (`/data/2.5/air_pollution`)
- Event-driven telemetry pipeline via `MonitoringEventBus`
- Automatic polling refresh + manual refresh
- Retry + timeout HTTP request handling
- City switching workflow (Next / Previous)
- Real-time dashboard updates with value interpolation
- Alert generation from weather + air quality thresholds
- API status and error visibility in UI
- XR world-space UI interaction (XRI + OpenXR)

### Current Scope Notes (Audited)
The following were part of earlier architecture discussions but are **not present in the current codebase**:
- `TimeAPIManager` / WorldTime runtime integration
- `StreamingManager` / `CameraFeedManager`
- RenderTexture / VideoPlayer live feed system

## 4. Monitoring Workflow
1. Scene bootstraps in `Demo.unity`.
2. `MonitoringDashboardController` ensures default city is selected from `EnvironmentApiConfig`.
3. Controller publishes `RequestRefresh(true)` through `MonitoringEventBus`.
4. `WeatherAPIManager` and `AirQualityAPIManager` listen for `CityChanged` / `RefreshRequested`.
5. Managers call APIs via `ApiRequestRunner` with timeout + retry.
6. Parsed telemetry is published back to `MonitoringEventBus`.
7. UI controller consumes telemetry events and updates top monitor text/icons/status.
8. `AlertSystem` consumes weather + AQI telemetry and publishes computed alert states.
9. UI reflects alert severity with text + status color + critical pulse.

## 5. System Architecture
```mermaid
flowchart LR
    UIButtons[Canvas_Interactable Buttons] --> BH[UIButtonHandler]
    BH --> MDC[MonitoringDashboardController]
    MDC -->|SetCity / RequestRefresh| BUS[MonitoringEventBus]

    BUS -->|CityChanged / RefreshRequested| WAPI[WeatherAPIManager]
    BUS -->|CityChanged / RefreshRequested| AAPI[AirQualityAPIManager]

    WAPI --> REQ[ApiRequestRunner]
    AAPI --> REQ
    REQ --> OW[(OpenWeather APIs)]

    WAPI -->|PublishWeather| BUS
    AAPI -->|PublishAirQuality| BUS
    WAPI -->|PublishApiStatus| BUS
    AAPI -->|PublishApiStatus| BUS

    BUS --> MDC
    BUS --> AS[AlertSystem]
    AS -->|PublishAlerts| BUS
    BUS --> MDC
```

## 6. API Integrations
| API | Endpoint | Used In | Status |
|---|---|---|---|
| OpenWeather Current Weather | `https://api.openweathermap.org/data/2.5/weather` | `WeatherAPIManager` | Implemented |
| OpenWeather Air Pollution | `https://api.openweathermap.org/data/2.5/air_pollution` | `AirQualityAPIManager` | Implemented |
| WorldTimeAPI | `https://worldtimeapi.org/...` | (none in current branch) | Not implemented in current branch |

### API Configuration
- Config asset: `Assets/API_Config/EnvironmentApiConfig.asset`
- ScriptableObject type: `XRMonitoring.Core.EnvironmentApiConfig`
- Config includes:
  - OpenWeather API key
  - Poll interval
  - Timeout / retry settings
  - City catalog (Bangalore, Chennai, Delhi, Tokyo, London)

## 7. XR Features
- OpenXR + XR Interaction Toolkit packages are installed.
- XR loader config:
  - Standalone: `OpenXRLoader`
  - Android: `OculusLoader`
- Scene contains XR rig prefab instance: **`XR Origin (XR Rig)`**.
- World-space interactive canvas: **`Canvas_Interactable`**.
- EventSystem configured with **`XRUIInputModule`** (active).
- `TrackedDeviceGraphicRaycaster` enabled on interactive canvas.

## 8. Live Feed Simulation
**Current repository status:** Not implemented.

Planned/previously discussed modules (`StreamingManager`, `CameraFeedManager`, VideoPlayer/RenderTexture routing) are not part of the current audited code under `Assets/Scripts`.

## 9. Alert System
Implemented in `XRMonitoring.Systems.AlertSystem`.

### Inputs
- `WeatherTelemetry`
- `AirQualityTelemetry`

### Outputs
- `AlertMessage[]`
- `AlertSeverity` (`Info`, `Warning`, `Critical`)

### Thresholds (default)
- Temperature warning/critical: `38C` / `45C`
- Wind warning/critical: `12 m/s` / `20 m/s`
- Humidity warning: `85%`
- PM2.5 warning/critical: `35` / `55 ug/m3`
- PM10 warning/critical: `80` / `120 ug/m3`

## 10. Scene Architecture
### Build Scene
- `Assets/Scenes/Demo.unity` (enabled in `EditorBuildSettings`)

### Key Root Objects (audited)
- `XR Origin (XR Rig)` (prefab instance)
- `Environment` (prefab instance)
- `SystemManagers`
- `UI`
- `EventSystem`
- `Directional Light`
- `Interactable`
- `Security Camera`
- `Permissions Manager` (prefab instance)

### Key Runtime Manager Objects under `SystemManagers`
- `MonitoringEventBus`
- `WeatherAPIManager`
- `AirQualityAPIManager`
- `MonitoringDashboardController`
- `AlertSystem`
- `UIButtonHandler`

### UI Interaction Surface
- `Canvas_Interactable`
  - `Next Button`
  - `Previous Button`
  - `Refresh Button`
  - `Alart Button` (scene naming typo retained)

## 11. Folder Structure
```text
Assets/
├── API_Config/
│   └── EnvironmentApiConfig.asset
├── Scenes/
│   └── Demo.unity
├── Scripts/
│   ├── API/
│   ├── Core/
│   ├── Data/
│   ├── Systems/
│   ├── UI/
│   └── Utilities/
├── XR/
│   ├── Loaders/
│   └── Settings/
└── Samples/
    └── XR Interaction Toolkit ...
```

## 12. Script Architecture
| Script | Namespace | Responsibility |
|---|---|---|
| `BaseApiManager.cs` | `XRMonitoring.API` | Shared city/refresh subscription lifecycle for API managers |
| `WeatherAPIManager.cs` | `XRMonitoring.API` | Fetch + parse weather telemetry, publish events/status |
| `AirQualityAPIManager.cs` | `XRMonitoring.API` | Fetch + parse AQI/PM telemetry, publish events/status |
| `ApiRequestRunner.cs` | `XRMonitoring.Core` | Coroutine HTTP GET with timeout/retry/backoff |
| `EnvironmentApiConfig.cs` | `XRMonitoring.Core` | ScriptableObject for API key, polling, cities |
| `MonitoringEventBus.cs` | `XRMonitoring.Core` | Central event hub for telemetry and UI orchestration |
| `EnvironmentDataModel.cs` | `XRMonitoring.Data` | Telemetry models, alert model, connection enums |
| `OpenWeatherResponseModels.cs` | `XRMonitoring.Data` | Weather response DTOs |
| `AirQualityResponseModels.cs` | `XRMonitoring.Data` | Air pollution response DTOs |
| `AlertSystem.cs` | `XRMonitoring.Systems` | Threshold evaluation and alert publication |
| `MonitoringDashboardController.cs` | `XRMonitoring.UI` | Main dashboard binding, animations, status, city cycling |
| `UIButtonHandler.cs` | `XRMonitoring.UI` | Inspector-driven UI button binding and city label sync |
| `ColorPaletteUtility.cs` | `XRMonitoring.Utilities` | Central color mapping for states/severity/pollution |

## 13. Event-Driven Systems
`MonitoringEventBus` events used in current branch:
- `CityChanged(CityDefinition)`
- `RefreshRequested(bool)`
- `WeatherUpdated(WeatherTelemetry)`
- `AirQualityUpdated(AirQualityTelemetry)`
- `ApiStatusUpdated(ApiStatusInfo)`
- `AlertsUpdated(IReadOnlyList<AlertMessage>, AlertSeverity)`

This removes hard references between API, alert, and UI layers and reduces update-loop coupling.

## 14. API Flow
```mermaid
sequenceDiagram
    participant UI as MonitoringDashboardController
    participant Bus as MonitoringEventBus
    participant W as WeatherAPIManager
    participant A as AirQualityAPIManager
    participant R as ApiRequestRunner
    participant OW as OpenWeather

    UI->>Bus: RequestRefresh(true)
    Bus->>W: RefreshRequested
    Bus->>A: RefreshRequested

    W->>R: GetJson(weatherUrl)
    A->>R: GetJson(airUrl)
    R->>OW: HTTP GET
    OW-->>R: JSON + status
    R-->>W: body/code
    R-->>A: body/code

    W->>Bus: PublishWeather + PublishApiStatus
    A->>Bus: PublishAirQuality + PublishApiStatus

    Bus->>UI: WeatherUpdated / AirQualityUpdated / ApiStatusUpdated
    Bus->>AlertSystem: WeatherUpdated / AirQualityUpdated
    AlertSystem->>Bus: PublishAlerts
    Bus->>UI: AlertsUpdated
```

## 15. Setup Instructions
### Prerequisites
- Unity **6000.3.14f1** (Unity 6)
- URP project
- Internet access for API calls
- OpenWeather API key

### Open Project
1. Open Unity Hub.
2. Add and open repository folder.
3. Open scene: `Assets/Scenes/Demo.unity`.

### Configure API
1. Select `Assets/API_Config/EnvironmentApiConfig.asset`.
2. Set `openWeatherApiKey`.
3. Verify city catalog and polling config.

### Wire Managers (if references break)
Under `SystemManagers` in scene:
- Ensure all managers reference `MonitoringEventBus`.
- Ensure API managers and dashboard reference `EnvironmentApiConfig`.

## 16. XR Setup
### Project-Level XR
- Packages present:
  - `com.unity.xr.openxr`
  - `com.unity.xr.interaction.toolkit`
  - `com.unity.xr.management`
  - `com.unity.inputsystem`
- XR settings assets exist under `Assets/XR/`.

### Scene-Level XR UI Requirements
- `EventSystem` active.
- `XRUIInputModule` active.
- `InputSystemUIInputModule` disabled for this scene’s XR UI path.
- `Canvas_Interactable` contains `TrackedDeviceGraphicRaycaster`.
- Background `Image` raycast target disabled to avoid blocking button hits.

## 17. Build Instructions
### Build Scene
- `Assets/Scenes/Demo.unity` is already enabled in build settings.

### Android (Quest-class target)
1. `File > Build Settings > Android > Switch Platform`.
2. Verify Player settings (IL2CPP, ARM64, min SDK 29 already configured).
3. Build APK/AAB.

### Standalone
1. `File > Build Settings > PC, Mac & Linux Standalone`.
2. Build and run.

## 18. Performance Optimization
Implemented optimization patterns in current code:
- Event-driven telemetry propagation (`MonitoringEventBus`) minimizes polling-style UI updates.
- No continuous `Update()` loops for telemetry/UI (critical alert pulse uses coroutine only when needed).
- Shared coroutine-based network utility with controlled retries (`ApiRequestRunner`).
- Per-metric animation coroutine reuse in dashboard (`animationCoroutines` dictionary).
- Minimal allocations in steady-state by reusing manager/event objects and avoiding per-frame network logic.
- Auto-refresh interval controlled centrally via config.

## 19. Technical Decisions
- **Event bus over direct coupling:** Simplifies integration between API, alerts, and UI.
- **ScriptableObject config:** Operational settings (API key/cities/polling) are editable without code changes.
- **API manager base class:** Standardizes refresh/city lifecycle and status publishing.
- **XR UI module isolation:** XRUIInputModule chosen as single active UI input driver in scene.

## 20. Challenges Faced
- XR canvas interaction conflicts due simultaneous UI modules on `EventSystem`.
- Raycast occlusion from full-screen canvas image on interactive canvas.
- Need to keep dashboard responsive while avoiding frame-wise polling logic.
- Error observability gaps addressed via detailed API status text and HTTP code messaging.

## 21. Future Improvements
- Reintroduce `TimeAPIManager` with resilient timezone fallback and endpoint failover.
- Add modular live feed subsystem (`CameraFeedManager`, `StreamingManager`, RenderTexture/VideoPlayer).
- Add offline cache + degraded mode for API outages.
- Add scriptable threshold profiles and environment presets.
- Add unit/integration tests for API parsing and alert thresholds.
- Add metrics exporter (edge/cloud telemetry relay).

## 22. Screenshots Placeholder Section
Add production screenshots here:
- XR dashboard overview
- Weather monitor close-up
- Air quality + alerts panel
- Button interaction (Next/Previous city)
- API status monitor

## 23. Credits
- Unity Engine, URP, XR Interaction Toolkit, OpenXR
- OpenWeather API (Weather + Air Pollution)
- Edgeforce Solutions domain references:
  - https://edgeforce.in/
  - https://edgeforce.in/solutions.php

## 24. Author
**Machine Test Candidate**  
Unity Developer Role Submission (Edgeforce Solutions)

---

## Appendix: Security Note
The audited config asset currently stores an OpenWeather key in plain text (`Assets/API_Config/EnvironmentApiConfig.asset`). For production or public repositories:
- rotate/regenerate the key,
- move secrets to secure runtime config,
- avoid committing live API credentials.
