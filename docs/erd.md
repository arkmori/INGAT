# INGAT implemented relational ERD

This diagram reflects the SQLite/EF Core schema currently implemented by `IngatDbContext` and its migrations. It is an ERD of persisted relational data, not a proposal for simulation entities that are currently kept in memory.

```mermaid
erDiagram
    USER_ACCOUNTS {
        uuid id PK
        string username "required, max 20"
        string normalized_username UK "required, max 20; unique index"
        string password_hash "required, max 512; salted hash representation"
        datetime created_at_utc "required"
        boolean login_phishing_tutorial_completed "required, default false"
    }
```

## Constraints and notes

- `id` is the primary key and is assigned by the application.
- `normalized_username` has unique index `ux_user_accounts_normalized_username`, which prevents case/spacing-normalized duplicate usernames.
- `password_hash` stores the encoded password-hashing parameters, salt, and derived hash; a plain-text password is not stored.
- `login_phishing_tutorial_completed` is introduced by the `LoginPhishingDomainTutorial` migration and defaults to `false` for existing and new rows.
- There are no relational foreign keys because the current SQLite model contains only `user_accounts`.
- SQLite migrations run on application startup. The database file is `%LOCALAPPDATA%\INGAT\ingat_data.db`.

## Data not represented here

Orders, inventory scenario records, employee tickets, mail templates, decisions, flags, active run state, and shift reports are currently seeded or held in memory; they are not SQLite tables. Completed run history is stored separately in `%LOCALAPPDATA%\INGAT\run_history.json`, not in the relational model. Update this ERD if those records become relational or if the instructor-approved scope requires a different persistent schema.
