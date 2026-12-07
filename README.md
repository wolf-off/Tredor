# Subjects CRUD

Angular-приложение + .NET Web API для CRUD по таблице `subject` в PostgreSQL.

## Структура

- `server/` — ASP.NET Core Web API (.NET 10, EF Core + Npgsql)
- `app/` — Angular 20 SPA
- `data/create.sql` — полный DDL базы (таблица `subject` уже должна существовать)

## Требования

- .NET SDK 10
- Node.js 20+ и npm
- PostgreSQL (таблица `subject` создаётся автоматически при старте сервера, если её нет)

## Логин/пароль от базы

Параметры подключения задаются в одном месте:

`server/appsettings.json` → секция `ConnectionStrings` → ключ `Default`.

```json
"ConnectionStrings": {
  "Default": "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres"
}
```

Поменяйте значения под свою базу:

- `Host` — адрес сервера (обычно `localhost`)
- `Port` — порт (обычно `5432`)
- `Database` — имя базы данных
- `Username` — логин
- `Password` — пароль

Эту же строку можно переопределить без правки файла через переменную окружения
`ConnectionStrings__Default` (двойное подчёркивание).

## Запуск

### 1. Сервер

```powershell
dotnet run --project server/SubjectApi.csproj --launch-profile http
```

API будет доступен на `http://localhost:5180` (Swagger/OpenAPI — `http://localhost:5180/openapi/v1.json`).

Проверить без Angular можно файлом `server/SubjectApi.http` (открыть в VS Code с расширением REST Client) или браузером: `http://localhost:5180/api/subjects`.

### 2. Клиент (Angular)

В другом терминале:

```powershell
cd app
npm install
npm start
```

Приложение откроется на `http://localhost:4200`.

Адрес API задан в `app/src/app/services/subject.service.ts` (константа `API_URL`).

## Примечания

- CORS уже настроен на `http://localhost:4200` (меняется в `server/appsettings.json`, ключ `Cors:AllowedOrigins`).
- Таблица `subject` создаётся при старте сервера (`CREATE TABLE IF NOT EXISTS`), так что отдельно `create.sql` запускать не обязательно.
