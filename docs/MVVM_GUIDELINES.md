# MAUI MVVM Guidelines

Use MVVM for new features and when refactoring existing UI in this repository.
`CommunityToolkit.Mvvm` is the standard implementation.

## Responsibilities

- **Views (`.xaml` and page code-behind):** define layout, bind controls to view-model properties and commands, and adapt framework-specific events or APIs.
- **ViewModels:** own screen state, user-action commands, validation, and presentation-ready values. They must not reference `VisualElement`, page controls, or manipulate the visual tree.
- **Models:** represent app data independently of a page or control. Convert platform or library types at the view boundary where practical.
- **Services:** encapsulate network, storage, and platform access behind interfaces registered through dependency injection.

For example, `MainPage` converts MapLibre's tap coordinate into the app's
`GeoCoordinate` model and applies the view-model's selected line to the
MapLibre source. Selection state, distance calculation, labels, and command
behavior belong to `MainPageViewModel`.

## Repository conventions

- Use `ObservableObject`, `[ObservableProperty]`, and `[RelayCommand]` from `CommunityToolkit.Mvvm`.
- Declare `x:DataType` on pages and data templates so bindings are compiled and type-checked.
- Bind buttons and other user actions to view-model commands instead of adding business logic to code-behind event handlers.
- Register view-models and pages in `MauiProgram` and inject them through constructors.
- Inject service interfaces into view-models; keep HTTP calls and response validation in services, not in pages or view-models.
- Keep code-behind small: initialize the view, connect platform/library callbacks, adapt data types, and perform view-only work such as loading a MapLibre style.
- Do not put services, platform objects, map controls, or UI elements in a view-model. Use app-owned models and service abstractions instead.
- Keep user-facing state observable and expose formatted values when that makes the XAML simpler.

When adding another screen, follow the same boundaries and update this guide
only when the repository's shared conventions change.
