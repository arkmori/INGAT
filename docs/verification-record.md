# INGAT verification record

**Run date:** 2026-12-12  
**Command:** `dotnet test Ingat.sln --no-restore --verbosity:minimal`  
**Result:** Command completed successfully (exit code 0). **223 tests passed, 0 failed, 0 skipped.**

| Test project | Result | Main areas exercised |
| --- | ---: | --- |
| `Ingat.App.Tests` | 138 passed | Account rules and hashing behavior, view-model navigation, browser behavior, tutorial flow, order-page interaction, reports, audio and window services. |
| `Ingat.Infrastructure.Tests` | 85 passed | Fictional mail delivery, inventory/order comparisons and decisions, flag/scoring rules, ticket selection and prompt de-duplication, shift objectives, and report calculations. |
| `Ingat.Domain.Tests` | No tests discovered | Project builds, but no runnable test cases are currently present. |
| `Ingat.Application.Tests` | No tests discovered | Project builds, but no runnable test cases are currently present. |

The two projects with no discovered test cases print “No test is available” warnings. They do not cause the solution test command to fail. The 223 passing count is the sum of the App and Infrastructure test suites.

## Acceptance evidence from automated tests

| Scenario | Evidence | Result |
| --- | --- | --- |
| Create an account and reject invalid, weak, mismatched, or duplicate credentials | `AccountServiceTests`, including username/password validation and hashing checks | Passed |
| Review delivered mail and apply its action/scoring rules | `MailboxServiceTests` and mail-related app view-model tests | Passed |
| Compare an order with its inventory record, then decide and flag it | `OrderCheckAndFlagTests`, `LogisticsRunServiceTests`, and `OrdersPageViewModelTests` | Passed |
| Draw ticket questions without repeating a prompt in the same run | `TicketServiceTests` | Passed |
| Resolve employee tickets and apply retry/scoring rules | `TicketServiceTests` and `TicketsPageViewModelTests` | Passed |
| Complete objectives, generate a shift report, and follow the tutorial through logout | `ShiftObjectivesServiceTests`, `ShiftReportTests`, `ShiftReportFlowTests`, and `TutorialViewModelTests` | Passed |
| Keep account and simulation behavior consistent through application navigation and invalid actions | `GameViewModelTests`, `BrowserNavigationTests`, account tests, and logistics tests | Passed |

## Not established by this test run

- The account service tests use test repositories; they do not establish that SQLite account data survives an application restart. The SQLite repository/migration path needs a dedicated persistence check.
- Completed run history is written to JSON. No test in the current suites verifies loading it after a fresh app/service start; active, unfinished run state is in memory.
- The published Windows x64 application has not been recorded as launched and checked outside Visual Studio. Run the release check on the actual published output before submission.
- The repository did not contain the instructor-approved Scope Reconciliation Sheet when this record was prepared. Confirm that these scenarios and the selected advanced capability match the approved project scope.

This record reports automated results from the isolated source copy prepared for review; it does not claim that the outstanding manual release and restart checks have been performed.
