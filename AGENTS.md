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

## Living documentation

The `docs/` folder contains living documentation that must stay in sync with the
code. Read the relevant file before changing its area, and update it in the same
change when the area changes:

- `docs/entity-map.md` — карта сущностей: таблицы, поля, связи, enum. Read/update
  it when changing the data model, entities, enums, relationships, `data/create.sql`,
  migrations, or `server/Data/AppDbContext.cs`.
- `docs/ai-attendance-import.md` — сценарий использования ИИ при импорте
  посещаемости (распознавание фото через Yandex serverless workflow + импорт).
  Read/update it when changing `server/Controllers/AttendanceController.cs`,
  `app/src/app/subjects/attendance.*`, or the `YandexWorkflow` settings.
- `docs/ai-response-generation.md` — сценарий использования ИИ при формировании
  ответа (YandexGPT function calling) и весь конвейер «почта → ответ → проверка».
  Read/update it when changing `server/Controllers/ResponsesController.cs`
  (обработка/проверка ответов), `server/Services/SyncService.cs`,
  `server/Util/FileTextExtractor.cs`, `agent_file_text`/`agent_answer`, or the
  `YandexAgent` settings.
- `docs/yandex-ai-studio-agent.md` — инструкция по настройке Yandex GPT (API-ключ,
  model_uri, формат function calling).
