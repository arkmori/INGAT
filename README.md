# I.N.G.A.T. - Desktop Simulation (C# / .NET 8 / Avalonia)

Cybersecurity-awareness simulation game, ITSD81 final project.
Authoritative scope: `(INGAT) ITSD81 Final Project Scope Reconciliation` (v1.2). If anything disagrees, the scope sheet wins.

## Requirements
- .NET SDK 8.0 or later (`dotnet --version`), Windows 10/11

## Run it
```
dotnet restore
dotnet build
dotnet run --project src/Ingat.App
dotnet test
```

## Architecture (layered, feature-based)
```
Ingat.App  ──►  Ingat.Application  ──►  Ingat.Domain
    │                                        ▲
    └──────►  Ingat.Infrastructure  ─────────┘   (Infrastructure also references Application)
```
Dependencies only point inward. Domain references nothing. Application never references Infrastructure or Avalonia.

| Project | Responsibility | Status |
|---|---|---|
| `Ingat.Domain` | Entities (Run, ShiftResult, Decision, PasswordRecall, ScenarioItem, ScenarioOption), enums, business rules | empty, Phase 2 |
| `Ingat.Application` | Features: Onboarding, PracticeAccount, Simulation, Scoring, RunHistory, Export. Services (ScenarioSeedAndTriggerService, SimulationScoringService, RunPersistenceService, CsvExportService), DTOs, interfaces, validation | empty, Phases 2-5 |
| `Ingat.Infrastructure` | IngatDbContext, EF configurations, migrations, seeding, repositories, SQLite `ingat_data.db`, atomic file writing | empty, Phase 2 |
| `Ingat.App` | Avalonia UI: retro desktop shell, Views/ViewModels by feature, cursors, converters, DI composition root | Phase 1 done |

### Ingat.App layout
```
Assets/Icons, Assets/Cursors/Original (untouched .cur/.ani), Assets/Cursors/Png (converted)
Themes/RetroTheme.axaml
Views/      Desktop (MainWindow, DesktopIconView) | Windows (RetroWindowView) | Onboarding (WelcomeView)
            Shared (TextWindowView, MessageBoxView) | Simulation | Results | History (later phases)
ViewModels/ same feature folders; ViewModelBase + RelayCommand at the root
Services/   WindowManagerService, DesktopAppLauncher (UI-shell services)
Cursors/    RetroCursors     Converters/  AssetImageConverter
```

### Tests (one project per layer)
`tests/Ingat.Domain.Tests`, `Ingat.Application.Tests`, `Ingat.Infrastructure.Tests`, `Ingat.App.Tests` (10 shell tests today).

## Rules
- No business logic in Views, code-behind or ViewModels. ViewModels call Application services.
- The practice password lives in memory only. Never saved to SQLite, CSV or logs.
- Scenarios are read-only during gameplay (seeded at startup, idempotent).
- `Ingat.Application` is also a C# namespace: in `Ingat.App` code, write `global::Avalonia.Application` when you mean Avalonia's type.

## Goodman Logistic (inventory and orders)
Source of truth: `goodman-logistic-inventory-context.md`. What the player sees is a pure function of the seed data and the shift number.
```
Ingat.Domain          Direction/EntryStatus/FlagReason enums, InventoryEntry (one state per shift), OrderRequest + hidden OrderTruth, FlagCatalog
Ingat.Application     ILogisticsSeed, InventoryProjection (entries, stock summary, history), LogisticsRunService (shift, decisions, flags, scoring)
Ingat.Infrastructure  InMemoryLogisticsSeed (14 entries, 14 orders + 4 earlier, 5 inventory checks) - swap for SQLite later
Ingat.App             InventoryViewModel/View (Inventory tab), OrdersPageViewModel/OrderRowViewModel/View (Orders page)
```
- Orders page: Accept, Deny, Flag, Details per order; **End shift** unlocks once every pending order has a decision; shift results show corrections; **Continue** updates the lists.
- Inventory tab: filters (dropdowns), stock summary, entry details with change history, masked partner contact, flag buttons.
- Scoring: Best 2 / Acceptable 1 / Unsafe 0, 38 points over 5 shifts. Decisions and flags never change the inventory.
- Every login starts a new run at Shift 1 (no persistence yet).

## Mail (Email tab)
Every shift a random batch of 5 to 9 mails arrives: harmless work mail, newsletters, advertisements, spam and phishing attempts (`MailboxService`, pool in `InMemoryMailTemplates`). The draw is random per run but fixed by the run's seed, so tests can replay it. Nothing repeats within a run, mails of later shifts are hidden until their shift starts, and the player never sees the category. All senders, links and attachments are fictional (`.example` domains, display text only). The filter puts most junk in Spam, but some slips into the Inbox and some phishing is caught.

## Shift objectives, tickets and the daily report
```
Ingat.Domain          EmployeeTicket, TicketOption
Ingat.Application     ActionScoring (+2 first try, +1 second try, 0 after, +1 max when correct but unhealthy),
                      TicketService (1 to 3 tickets per shift, 3 tries each), ThreatLog, ShiftObjectivesService (objective list + daily report)
Ingat.Infrastructure  InMemoryTicketSeed - PLACEHOLDER, member one replaces it with the real 100+ tickets
Ingat.App             Home (objectives with ticks), Tickets (+ tutorial fake-update prompt), Inventory (moved from the browser), Logs and Reports (daily report), sound effects (see below)
```
Shift 1 is the tutorial and is shown as shift 0 in the report; later shifts are numbered 1, 2, ...

## Sound effects
Files live in `src/Ingat.App/Assets/Audio` and are played by `SoundEffectPlayer` (volume and mute follow Settings). Credit: khinsider.

| Action | Sound |
|---|---|
| Correct choice (right ticket answer, best mail verdict) | `fnaf_score.mp3` |
| Wrong choice (wrong ticket answer, weaker mail verdict, opening a phishing link) | `fnaf_error.mp3` |
| Flag an order or inventory record, or log out mid-shift | `put_down.mp3` |
| End shift | `fnaf_shiftcomplete.mp3` |
| Log out after the shift was ended | `confeti_yey.mp3` |

When the shift ends, the "Shift complete" picture (`Assets/Screens/shift_comp.jpg`) fades in over 1.5 s while the sound plays, then fades out over 3 s once the sound has ended. The background music is silenced when the shift ends and comes back when the next shift starts or the player logs out (Settings volume and mute are not changed). The End shift button is in the sidebar above Logout, and "End shift" and "Log out" are the last two objectives of every shift.

Accepting or denying an order makes no correct/wrong sound. Mail: Report on phishing is correct; any weaker verdict on phishing is wrong; Mark as read on a harmless mail is correct.

## Phase status
- [x] Phase 1: retro desktop shell + layered solution structure
- [ ] Phase 2: Domain entities, IngatDbContext, ScenarioSeedAndTriggerService (idempotent seed + validation)
- [ ] Phase 3: onboarding, practice account + password recall, simulation screens
- [ ] Phase 4: SimulationScoringService, RunPersistenceService (transaction per shift)
- [ ] Phase 5: Run History screen, CsvExportService, win-x64 publish
