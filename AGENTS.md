# Project conventions

## Structure

- `app/` — Angular 20 SPA (client)
- `server/` — ASP.NET Core Web API (.NET 10, EF Core + Npgsql)
- `data/` — PostgreSQL schema

## Database schema

- `data/create.sql` — the current full schema (source of truth).
- The server runs idempotent DDL on startup (`CREATE TABLE IF NOT EXISTS`,
  `CREATE TYPE` in `DO` blocks, guarded `ALTER`) for the tables it manages.
- Connection string: `server/appsettings.json` → `ConnectionStrings:Default`.

## Schema changes

When the schema changes, in `data/`:

1. Add a numbered migration file `migrations/NNNN_description.sql` with the change.
2. Update `data/create.sql` so it reflects the new schema.
3. If existing databases must be migrated automatically, add the equivalent
   idempotent statement to the startup DDL in `server/Program.cs`.

## UI texts and tooltips

- Navigation items and action buttons carry `title` tooltips, and import modals
  describe the expected input format.
- When the behavior of a feature changes, update its tooltip/description
  accordingly so the help text stays accurate.
