# Repository Guidelines

## Project Structure

Placar is an offline Windows x64 scoreboard built with C#, .NET 11, WinUI 3, and SQLite. Build the three projects through the root Placar.sln. All use the Placar namespace.

- src/Core/Core.csproj targets .NET 11 without Windows dependencies. It owns the domain records, Ranking, RegistrationRules and the IStore contract.
- src/Infra/Infra.csproj references Core. Store implements IStore with SQLite. Spreadsheet imports the workbook. PhotoDecoder uses FFmpeg for HEIC and WebP. PhotoReader uses Windows OCR and patterns.bin.
- src/WinUiInterface/WinUiInterface.csproj references Core and Infra. App.xaml.cs creates the store and dashboard or runs the self-test. src/WinUiInterface/Views contains the WinUI controls, dialogs, picker and rendering. src/WinUiInterface/ViewModels coordinates history, photo processing, registration, selections, score entry and results. Keep ViewModels independent of WinUI controls.
- Preserve Placar.exe, the SQLite schema and serialized player fields. App.OpenStore detects Placar.sln four levels above the executable to use Dados/placar.db. Deployed copies use %LOCALAPPDATA%\PlacarKart.
- Keep Personagens/*.png, patterns.bin and Material/*.xlsx in the output. Material also contains the HEIC test fixture.

## Build and Run

Run PowerShell commands from the repository root. Install the .NET 11 SDK and make FFmpeg available on PATH for HEIC decoding. The build expects dependencies in the local NuGet cache. Keep remote package sources disabled.

- `dotnet build Placar.sln` builds the Debug executable. Close the running app before rebuilding.
- `.\Compilar.cmd` builds and launches the app.
- `.\Abrir.cmd` launches the existing build or recompiles if the executable or DLL is missing.

## Coding Style

Use four spaces, the file-scoped `Placar` namespace, PascalCase for types and methods, and camelCase for locals and private fields. Apply Object Calisthenics with small cohesive types, explicit domain names, guard clauses and shallow methods. Use self-explanatory code without source comments. Keep user-facing text in Brazilian Portuguese. Await image processing and database work from UI handlers to keep the window responsive.

## Testing

Run the built-in checks in `src/WinUiInterface/Tests/SelfTest.cs` after building.

```powershell
& .\bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.exe --test | Out-Null
Get-Content .\test.log
```

Expect exit code zero and `OK`. The suite uses a temporary database and checks the history, photo editor, scoring, registration and selection controls. Run it from the repository root so it finds the HEIC fixture. Add regression checks with descriptive failure messages for changes to scoring, recognition, registration, or persistence. Manually verify changed UI workflows. No coverage threshold is configured.

## Commits and Pull Requests

This checkout has no Git history to establish a commit convention. Use short imperative summaries such as `Prevent duplicate player selections`. Describe the change, link relevant issues, and report test results. Include screenshots for UI changes with personal details hidden. Keep `Dados/`, logs, and build outputs out of commits.
