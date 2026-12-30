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

## Architecture and Coding Standards

### MVVM (Model–View–ViewModel)

- Keep domain models and business rules in Core. Ranking calculates scores and RegistrationRules validates players. Core must remain independent of WinUI, SQLite and Infra.
- Keep persistence, spreadsheet import and image recognition in Infra. Use IStore for storage operations and wire the concrete Store in App.xaml.cs.
- Let ViewModels own screen state and coordinate user actions. DashboardViewModel manages history, selection and saving. ResultViewModel prepares the result text. Expose changes through properties and notifications without referencing WinUI controls.
- Keep Views responsible for layout, dialogs, file pickers, rendering and forwarding user actions. For example, the View collects the score inputs, DashboardViewModel coordinates saving, and Ranking checks the scores.
- Await image processing and database operations from UI handlers. Keep blocking work off the UI thread.

### Self-explanatory code

- Use names that describe the domain and the intent of each operation. Prefer ReadPlayers, ValidateProfile and SuggestedIndex over generic names such as Process or Handle.
- Make the main workflow easy to read from top to bottom. Extract validation, calculations and side effects into named methods so each step is clear without reading its implementation.
- Use named constants for unexplained thresholds and repeated values. Express intent through names, types and regression tests. Keep source code free of comments.
- Use four spaces, the file-scoped Placar namespace, PascalCase for types and methods, and camelCase for locals and private fields. Keep user-facing text in Brazilian Portuguese.

### Object Calisthenics

- Give each class one responsibility and each method one task. Split a type when unrelated changes repeatedly affect it.
- Prefer one level of indentation per method. Use guard clauses for invalid input and early returns for completed cases. Extract nested branches and loops into named operations.
- Put behavior next to the data it uses. For example, Placement computes its own points and Score sums the placements. Reuse these calculations in every screen.
- Encapsulate values and collections that share validation or business rules. Expose meaningful operations, limit writable state and avoid reaching through chains of objects to modify their internals.

## Testing

Run the built-in checks in `src/WinUiInterface/Tests/SelfTest.cs` after building.

```powershell
& .\bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.exe --test | Out-Null
Get-Content .\test.log
```

Expect exit code zero and `OK`. The suite uses a temporary database and checks the history, photo editor, scoring, registration and selection controls. Run it from the repository root so it finds the HEIC fixture. Add regression checks with descriptive failure messages for changes to scoring, recognition, registration, or persistence. Manually verify changed UI workflows. No coverage threshold is configured.

## Commits and Pull Requests

This checkout has no Git history to establish a commit convention. Use short imperative summaries such as `Prevent duplicate player selections`. Describe the change, link relevant issues, and report test results. Include screenshots for UI changes with personal details hidden. Keep `Dados/`, logs, and build outputs out of commits.
