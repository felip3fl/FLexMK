# Repository Guidelines

## Project Structure

Placar is an offline Windows x64 scoreboard built with C#, .NET 11, WinUI 3, and SQLite. Source files live beside `Placar.csproj`.

- `App.xaml.cs` starts the dashboard or runs the self-test.
- `Dashboard.cs` handles match results and history. `Registration.cs` contains player registration and selection.
- `Data.cs` contains scoring, spreadsheet import, and SQLite storage.
- `PhotoReader.cs` uses Windows OCR and `patterns.bin` to read results. `Material/` holds the original workbook and HEIC test photo.

## Build and Run

Run PowerShell commands from the repository root. Install the .NET 11 SDK and make FFmpeg available on PATH for HEIC decoding. The build expects dependencies in the local NuGet cache. Keep remote package sources disabled.

- `dotnet build Placar.csproj` builds the Debug executable. Close the running app before rebuilding.
- `.\Compilar.cmd` builds and launches the app.
- `.\Abrir.cmd` launches the existing build or recompiles if the executable or DLL is missing.

## Coding Style

Use four spaces, the file-scoped `Placar` namespace, PascalCase for types and methods, and camelCase for locals and private fields. Match nearby formatting. Keep user-facing text in Brazilian Portuguese. Await image processing and database work from UI handlers to keep the window responsive.

## Testing

Run the built-in checks in `SelfTest.cs` after building.

```powershell
& .\bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.exe --test | Out-Null
Get-Content .\test.log
```

Expect exit code zero and `OK`. The suite uses a temporary database. Add regression checks with descriptive failure messages for changes to scoring, recognition, registration, or persistence. Manually verify changed UI workflows. No coverage threshold is configured.

## Commits and Pull Requests

This checkout has no Git history to establish a commit convention. Use short imperative summaries such as `Prevent duplicate player selections`. Describe the change, link relevant issues, and report test results. Include screenshots for UI changes with personal details hidden. Keep `Dados/`, logs, and build outputs out of commits.