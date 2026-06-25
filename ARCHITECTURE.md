# SuperBIN Architecture Design

## 1. System Overview

This document defines a target architecture for a modern WPF-based industrial control application built on .NET 10 using the MVVM pattern.

The system manages:
- user interaction through a WPF UI,
- recipe and workflow execution,
- persistence of configuration and measurement data,
- hardware interaction for Camera, Laser, and Sensors.

The architecture is designed to be:
- modular,
- testable,
- extensible,
- hardware-agnostic at the application layer,
- compatible with plugin-based hardware integration.

---

## 2. Architectural Goals

- Follow MVVM strictly.
- Keep UI thin and presentation-focused.
- Ensure all hardware operations route through Services.
- Keep ViewModels testable through interfaces.
- Support multiple hardware implementations through abstractions and plugins.
- Separate data access behind Repository interfaces.
- Enable future extension without rewriting the core application.

---

## 3. Target Solution Structure (.NET 10)

```text
SuperBIN.sln
├── src/
│   ├── SuperBIN.App/                     # WPF host application
│   ├── SuperBIN.UI/                      # XAML views, controls, styles
│   ├── SuperBIN.ViewModels/              # ViewModels and commands
│   ├── SuperBIN.Application/            # Use cases / application orchestration
│   ├── SuperBIN.Domain/                  # Domain models and business rules
│   ├── SuperBIN.Infrastructure/         # Logging, config, DI helpers, utilities
│   ├── SuperBIN.Services.Abstractions/   # Hardware service contracts
│   ├── SuperBIN.Services.Implementation/ # Hardware service implementations
│   ├── SuperBIN.Repositories.Abstractions/
│   ├── SuperBIN.Repositories.Sqlite/     # SQLite repository implementation
│   ├── SuperBIN.Hardware.Camera/        # Camera adapter/plugin
│   ├── SuperBIN.Hardware.Laser/         # Laser adapter/plugin
│   ├── SuperBIN.Hardware.Sensors/       # Sensor adapter/plugin
│   └── SuperBIN.Plugins/                 # Plugin discovery and registration
├── tests/
│   ├── SuperBIN.ViewModels.Tests/
│   ├── SuperBIN.Application.Tests/
│   └── SuperBIN.Services.Tests/
└── docs/
    └── architecture.md
```

---

## 4. Project Descriptions

### SuperBIN.App
Responsible for:
- application startup,
- dependency injection registration,
- window composition,
- plugin loading,
- global exception handling.

This project should be the only place that wires the application together.

### SuperBIN.UI
Responsible for:
- WPF windows,
- pages,
- user controls,
- data templates,
- styles and resources.

It should not:
- access hardware directly,
- contain business logic,
- know about device SDKs.

### SuperBIN.ViewModels
Responsible for:
- exposing observable state to the UI,
- handling user commands,
- coordinating UI-level workflows,
- invoking application services.

ViewModels should depend on abstractions, not concrete hardware classes.

### SuperBIN.Application
Responsible for:
- application use cases,
- workflow orchestration,
- validation and decision logic,
- coordination between services and repositories.

This layer acts as the boundary between UI and infrastructure.

### SuperBIN.Domain
Responsible for:
- domain entities,
- value objects,
- enums,
- business rules that are independent of UI and hardware.

This layer should remain pure and testable.

### SuperBIN.Infrastructure
Responsible for:
- logging,
- configuration access,
- DI helpers,
- file system utilities,
- common infrastructure concerns.

### SuperBIN.Services.Abstractions
Responsible for:
- defining contracts for hardware interaction.

Examples:
- `ICameraService`
- `ILaserService`
- `ISensorService`

### SuperBIN.Services.Implementation
Responsible for:
- implementing service contracts,
- coordinating hardware behavior,
- using plugin adapters,
- handling retries, timeouts, and error translation.

### SuperBIN.Repositories.Abstractions
Responsible for:
- repository contracts for persistence operations.

Examples:
- `IRecipeRepository`
- `IMeasurementRepository`
- `IConfigurationRepository`

### SuperBIN.Repositories.Sqlite
Responsible for:
- SQLite persistence,
- DTO mapping,
- query execution,
- storage of recipes, measurements, settings, and logs.

### SuperBIN.Hardware.Camera
Responsible for:
- camera-specific implementation,
- SDK integration,
- image capture logic,
- connection management.

### SuperBIN.Hardware.Laser
Responsible for:
- laser-specific implementation,
- power setting and firing logic,
- status monitoring,
- device communication.

### SuperBIN.Hardware.Sensors
Responsible for:
- sensor-specific implementation,
- reading values,
- calibration and streaming integration.

### SuperBIN.Plugins
Responsible for:
- plugin discovery,
- registration of hardware capabilities,
- optional runtime loading of device implementations.

---

## 5. Layer Responsibilities

| Layer | Responsibility | Depends On |
|---|---|---|
| UI | Displays screens and captures user interaction | ViewModels |
| ViewModel | Exposes state and commands | Application services |
| Application | Orchestrates business behavior | Domain, services, repositories |
| Domain | Core business models and rules | None |
| Services | Hardware abstraction and control workflows | Domain, abstractions |
| Repositories | Data persistence and retrieval | Domain |
| Infrastructure | Cross-cutting concerns | None |

---

## 6. Dependency Flow

```text
User
  ↓
WPF UI
  ↓
ViewModel
  ↓
Application Service
  ↓
Repository / Hardware Service
  ↓
Plugin Adapter / Device SDK
```

### Dependency direction rule

```text
UI -> ViewModel -> Application -> Service/Repository -> Plugin/Device
```

No layer should depend on a lower layer in the reverse direction.

---

## 7. MVVM Design Rules

- The View should contain only UI markup and minimal code-behind.
- The ViewModel should contain observable state and commands.
- The ViewModel should not directly access device SDKs.
- The ViewModel should not contain hardware-specific implementation logic.
- All hardware operations must be invoked through services.
- ViewModels must be testable with mock or fake implementations.

---

## 8. Hardware Abstraction Design

The hardware layer should be abstracted behind service interfaces so the rest of the application is independent of specific vendors or SDKs.

### Hardware abstraction principle

```text
Application layer talks to abstractions.
Concrete hardware implementations live behind adapters/plugins.
```

### Service boundaries

- Camera services manage image capture and stream control.
- Laser services manage power state, firing, and configuration.
- Sensor services manage readings, calibration, and monitoring.

### Example hardware flow

1. ViewModel requests a capture action.
2. Application service invokes `ICameraService.CaptureAsync()`.
3. Camera service delegates to the active camera plugin.
4. Plugin uses the device SDK.
5. Result is returned as a domain model or DTO.

---

## 9. Interface Examples

### Camera service interface

```csharp
public interface ICameraService
{
    Task<bool> ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task<CameraFrame> CaptureAsync(CancellationToken cancellationToken = default);
    Task StartStreamAsync(CancellationToken cancellationToken = default);
    Task StopStreamAsync(CancellationToken cancellationToken = default);
}
```

### Laser service interface

```csharp
public interface ILaserService
{
    Task<bool> ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task SetPowerAsync(double powerWatts, CancellationToken cancellationToken = default);
    Task FireAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task<LaserStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}
```

### Sensor service interface

```csharp
public interface ISensorService
{
    Task<bool> ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task<SensorReading> ReadAsync(CancellationToken cancellationToken = default);
    Task CalibrateAsync(CancellationToken cancellationToken = default);
}
```

### Repository interface

```csharp
public interface IRecipeRepository
{
    Task<Recipe> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Recipe>> GetAllAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(Recipe recipe, CancellationToken cancellationToken = default);
}
```

---

## 10. Design Patterns Used

### Dependency Injection
Used to inject services, repositories, and hardware plugins into ViewModels and application services.

### Factory Pattern
Used to create the correct hardware implementation based on configuration or runtime discovery.

### Repository Pattern
Used to isolate persistence logic from the application layer.

### Service Pattern
Used to encapsulate hardware use cases behind stable interfaces.

### Plugin Architecture
Used to allow camera, laser, and sensor implementations to be added or swapped independently.

---

## 11. Example Runtime Composition

```text
App Startup
  → Register DI container
  → Load plugins
  → Initialize services
  → Create main window
  → Bind ViewModel with injected services
```

Example composition:

```csharp
services.AddSingleton<IRecipeRepository, SqliteRecipeRepository>();
services.AddSingleton<ICameraService, CameraService>();
services.AddSingleton<ILaserService, LaserService>();
services.AddSingleton<ISensorService, SensorService>();
services.AddTransient<MainViewModel>();
```

---

## 12. Testability Strategy

The architecture keeps ViewModels and application services testable by using interfaces.

### Example testable design
- Unit test ViewModels by providing fake services.
- Unit test application services by mocking repositories and hardware services.
- Unit test hardware adapters independently.

This supports isolated, fast, and reliable automated tests.

---

## 13. Migration Strategy from the Current Solution

### Phase 1 — Establish the target structure
- Create the new project skeleton under a new solution.
- Introduce .NET 10 WPF host and modular project layout.
- Add DI registration and application bootstrap.

### Phase 2 — Extract abstractions
- Define interfaces for camera, laser, sensor, recipe, and configuration access.
- Move current hardware integration logic behind these abstractions.

### Phase 3 — Introduce the application layer
- Move orchestration logic out of the current large ViewModel.
- Create application services for workflows such as capture, measure, and run recipe.

### Phase 4 — Replace direct hardware access
- Remove direct hardware calls from the UI and ViewModels.
- Route all hardware activity through service implementations.

### Phase 5 — Introduce repositories
- Move database access from the UI/application flow into repositories.
- Keep persistence operations behind repository interfaces.

### Phase 6 — Refactor UI to MVVM-first
- Replace direct window/dialog orchestration in ViewModels with service-driven commands.
- Keep XAML focused on binding and presentation.

### Phase 7 — Plugin enablement
- Wrap current vendor-specific integrations into camera/laser/sensor plugins.
- Introduce runtime discovery and registration.

### Phase 8 — Cutover and validation
- Run the new architecture in parallel with the legacy solution.
- Validate workflows, hardware behavior, and persistence.
- Remove old monolithic orchestration paths once stable.

---

## 14. Recommended Architectural Principles

- UI should never access hardware directly.
- All hardware operations go through Services.
- ViewModels should remain focused on state and commands.
- Repositories own persistence.
- Plugins isolate hardware vendor complexity.
- The application layer should coordinate behavior, not contain UI details.

---

## 15. Summary

The proposed architecture transforms the current solution from a tightly coupled WPF application into a modular, layered, and testable system.

It provides:
- clear separation of concerns,
- stronger MVVM compliance,
- service-based hardware abstraction,
- repository-based persistence,
- plugin-ready extensibility,
- a sustainable migration path for the existing solution.
