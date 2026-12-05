# Win11 Taskbar Glass V3

Windows 11 taskbar material experiment. Built with C# / .NET 8 WinForms.

## V3 changes
- Every apply action immediately updates the status area with an attempt number.
- Writes a diagnostic log to `%LOCALAPPDATA%\Win11TaskbarGlass\diagnostic.log`.
- Adds a diagnostic window showing OS/process details and detected primary/secondary taskbar windows.
- Reports each taskbar HWND and the Win32 error code returned by `SetWindowCompositionAttribute`.
- Clarifies that a successful API return does not guarantee a visible material change; this API is undocumented.

## Build
Use the included GitHub Actions workflow. Push to `main`/`master`, or run the workflow manually from Actions. Download the artifact named `Win11TaskbarGlass-V3-Windows-x64`.

## Important
The accent policy API used here is undocumented and may behave differently across Windows builds. V3 improves observability; it cannot guarantee that Windows 11 IoT Enterprise LTSC accepts or displays every effect.
