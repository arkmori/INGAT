# I.N.G.A.T. - Desktop Simulation (C# / .NET 8 / Avalonia)

Cybersecurity-awareness simulation game, ITSD81 final project.
Authoritative scope: `(INGAT) ITSD81 Final Project Scope Reconciliation` (v1.2). If anything disagrees, the scope sheet wins.

## Requirements
- .NET SDK 8.0 or later (`dotnet --version`)
- Windows 10/11 (Visual Studio 2022, VS Code or Rider all work)

## Run it
```
dotnet restore
dotnet build
dotnet run --project src/Ingat.App
dotnet test
```

## Project layout
```
src/Ingat.App
  Assets/Icons            pixel-art desktop icons (PNG)
  Assets/Cursors/Original the ORIGINAL Jeelh .cur/.ani files (untouched)
  Assets/Cursors/Png      the same cursors converted to PNG (Avalonia can't load .cur/.ani)
  Cursors/RetroCursors.cs loads each cursor with its exact hotspot
  Themes/RetroTheme.axaml Win95/98 look: bevels, buttons, title bars, taskbar
  Services/               WindowManagerService, DesktopAppLauncher  (later: the 4 approved game services)
  ViewModels/             MainWindowViewModel + window/icon/content ViewModels
  Views/                  MainWindow, RetroWindowView, DesktopIconView, WelcomeView, ...
tests/Ingat.Tests         xUnit
```

## Cursor notes
- `Normal Select` = pointer, `Select` = hand (buttons), `Text Select` = I-beam (text boxes),
  `Unavailable` = disabled controls, `Move` = while dragging a title bar,
  `Verticle/Horizontal/Diagonal Resize` = window edges and corner, `Busy` = busy state.
- `.ani` files (Busy, Working In Background) are animated. Avalonia cursors are static, so the first frame is used.
- To switch to the light set change `Root` in `RetroCursors.cs` from `Dark` to `Light`.

## Phase status
- [x] Phase 1: retro desktop shell (icons, windows, taskbar, Programs menu, clock, note, cursors)
- [ ] Phase 2: IngatDbContext, 6 entities, ScenarioSeedAndTriggerService (idempotent seed + validation)
- [ ] Phase 3: onboarding, practice account + password recall, SimulationRunView
- [ ] Phase 4: SimulationScoringService, RunPersistenceService (transaction per shift)
- [ ] Phase 5: RunHistoryExportView, CsvExportService, win-x64 publish
