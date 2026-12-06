# Eye Movie

A native Windows app (C# / .NET 8 / WinUI 3, Windows App SDK 2.4) rebuilding the
Mac iMovie 10.4.2 interface and editing features.

It is built from the iMovie research and browser template in
`imovie-rebuild/starting-ui` (REA traces of the original app + measured screenshots).
No Apple code, fonts or images are included.

## Status
- Slice 1: Projects start screen (iMovie toolbar + projects header from the REA layout files) and
  the Movie/Trailer picker.

## Build
Windows only (WinUI 3 XAML compiles only on Windows). GitHub Actions builds every
push to `main` on `windows-latest`, launches the app, clicks through it, and uploads
screenshots (`ui-results`) and the runnable app folder (`EyeMovie-x64`).
Run `EyeMovie.exe` from that folder; nothing needs installing.

## Logs
`%LOCALAPPDATA%\EyeMovie\logs\app.log`. Builds made by the CI also upload it for debugging.
