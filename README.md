# Win11 Taskbar Glass V2

Windows 11 taskbar appearance utility built with C# / .NET 8 WinForms.

## V2 changes
- Replaced fixed-position controls with DPI-aware table layouts and a resizable window (designed to avoid clipping at 125% scaling).
- Added visible apply status and error details instead of silently failing.
- Detects the primary taskbar and secondary taskbars.
- Reports when the taskbar window or the Windows composition API cannot be reached.
- Keeps the tray icon, startup option, and restore-default action.

## Important compatibility note
The taskbar effect is applied through `SetWindowCompositionAttribute` / `WCA_ACCENT_POLICY`, an undocumented Windows interface. Windows updates, editions, policies, and Explorer implementation may change its behavior. A successful API return means Windows accepted the request; it does not guarantee every visual effect is rendered identically on every system.

## Build
Use the included GitHub Actions workflow to publish a self-contained Windows x64 build. See `BUILD_ON_GITHUB.md`.
