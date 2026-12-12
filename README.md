# INGAT

INGAT is a Windows desktop cybersecurity-awareness simulation. Players work through fictional email, employee-ticket, purchase-order, and inventory scenarios, then review shift objectives and reports. The interface uses an in-game desktop and browser; it does not browse the public internet.

## Requirements

- Windows 10 or 11, x64
- .NET 8 SDK to build, test, or run from source
- NuGet access during the initial restore

## Build, test, and run

From the repository root:

```powershell
dotnet restore Ingat.sln
dotnet build Ingat.sln --no-restore
dotnet test Ingat.sln --no-restore
dotnet run --project src/Ingat.App/Ingat.App.csproj
```

`Ingat.Domain.Tests` and `Ingat.Application.Tests` currently contain no discoverable tests. The test command may print a “No test is available” warning for those projects; see [the verification record](docs/verification-record.md) for the latest run and suite counts.

## Publish for Windows x64

Create a self-contained release build with the .NET 8 SDK:

```powershell
dotnet publish src/Ingat.App/Ingat.App.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
```

The published files are written to `publish/win-x64`. Test that output on a Windows x64 machine outside Visual Studio before distributing it. Publishing is documented here; a verified publish/release check is not yet recorded.

## Main workflows

- **Review suspicious messages:** inspect fictional mail, assess senders, links, and attachments, then choose an action. Mail outcomes contribute to shift objectives and scoring.
- **Verify orders against inventory:** open an order comparison, review the order and warehouse record, accept or deny the request, and flag relevant discrepancies. Decisions affect scoring and shift reports; the inventory scenario data itself is read-only.
- **Resolve employee tickets:** review a fictional employee query and choose a response. Attempts affect scoring and objective progress.
- **Generate a shift report:** complete required work objectives, generate the daily report, end the shift, and review the result.

The ticket seed contains 120 employee-specific ticket records built from 30 distinct question prompts (each prompt has four employee versions). A run draws each prompt at most once across all shifts; returning to the Tickets page during the same shift shows that shift's existing questions and answers.

The tutorial guides the first run through the major steps. The app also includes account creation/login, settings, a browser-update safety exercise, and local run history.

## Architecture

The solution uses C#, .NET 8, Avalonia, MVVM, dependency injection, EF Core, and SQLite.

| Project | Responsibility |
| --- | --- |
| `src/Ingat.Domain` | Account and simulation entities, enums, and value objects. |
| `src/Ingat.Application` | Account rules, mail/ticket/logistics workflows, scoring, objectives, and DTOs. |
| `src/Ingat.Infrastructure` | SQLite account repository, EF Core context and migrations, and fictional in-memory scenario seeds. |
| `src/Ingat.App` | Avalonia desktop UI, view models, app composition, and local settings/run-history storage. |
| `tests/*` | xUnit tests for app behavior and the in-memory simulation services. |

## Data and persistence

- SQLite is created under `%LOCALAPPDATA%\INGAT\ingat_data.db`. On startup, EF Core applies migrations with `Database.Migrate()`.
- The relational schema currently stores user accounts: username, normalized username, password hash, creation time, and the login-phishing-tutorial completion flag. Normalized usernames have a unique index. Plain-text passwords are not stored.
- Completed run history is stored separately as JSON at `%LOCALAPPDATA%\INGAT\run_history.json`.
- Orders, inventory scenario records, tickets, mail templates, active run progress, and shift reports are currently seeded or held in memory. They are not relational SQLite records and do not persist as operational data across an application restart. Closing the browser window within the running app preserves that in-memory session; exiting the whole app does not.
- Desktop icon positions are stored in `%LOCALAPPDATA%\INGAT\desktop_layout.json`. Audio and display settings are currently session-only. No external API is required; scenario senders, links, and attachments are fictional.

See [the implemented relational ERD](docs/erd.md) and [the verification record](docs/verification-record.md).

## Project hand-in notes

The approved Midterm-to-Final Scope Reconciliation Sheet was not present in this repository when these documents were prepared. Confirm the selected workflows and advanced capability against the instructor-approved sheet, and include that sheet with the submission. The handout also calls for a release check of the published app; do that before hand-in.

Known limitations: operational simulation data is not stored in SQLite; unfinished runs are lost when the app exits; the Windows x64 publish command has not yet been validated as a release artifact; and no external service integration is implemented.
