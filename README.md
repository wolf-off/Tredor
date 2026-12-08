# Teacher dashboard + Subjects CRUD

Angular-приложение + .NET Web API. Дашборд ответов учеников + предметы (`subject`), работы (`work`), ученики (`student` через `enrollment`).

## Структура

- `server/` — ASP.NET Core Web API (.NET 10, EF Core + Npgsql)
- `app/` — Angular 20 SPA
- `data/create.sql` — полный DDL базы

## Требования

- .NET SDK 10
- Node.js 20+ и npm
- PostgreSQL (таблицы и enum-типы создаются автоматически при старте сервера, если их нет)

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

Эндпоинты:

- `/api/dashboard` — ответы, требующие внимания (сгруппированы по предметам)
- `/api/responses/{id}` — просмотр ответа с артефактами
- `/api/responses/{id}/reply` — ответ преподавателя
- `/api/subjects` — CRUD по предметам
- `/api/subjects/{id}/works`, `/api/works/{id}` — работы предмета (поле `due_at` — только дата)
- `/api/works/{workId}/key-fields`, `/api/key-fields/{id}` — параметры работы
- `/api/works/{workId}/blocks`, `/api/blocks/{id}` — артефакты работы
- `/api/works/{workId}/key-field-values` — значения параметров по студентам (просмотр/редактирование/импорт)
- `/api/subjects/{id}/students` — ученики предмета (зачисление/отчисление)
- `/api/students/{id}` — просмотр/редактирование ученика (сущность общая для всех предметов)

Проверить без Angular можно файлом `server/SubjectApi.http` (открыть в VS Code с расширением REST Client) или браузером: `http://localhost:5180/api/subjects`.

### 2. Клиент (Angular)

В другом терминале:

```powershell
cd app
npm install
npm start
```

Приложение откроется на `http://localhost:4200`.

Адрес API задан в константе `BASE` внутри сервисов `app/src/app/services/*.service.ts`.

## Структура интерфейса

- `/` — дашборд: ответы без ответа преподавателя или с ошибками, сгруппированы по предметам
- `/responses/{id}` — полный ответ: все артефакты + поле для ответа преподавателя
- `/subjects` — список предметов (создание/просмотр/редактирование/удаление)
- `/subjects/{id}` — страница предмета: список работ + переход к ученикам
- `/subjects/{id}/works/{workId}` — страница работы: параметры и артефакты (CRUD)
- `/subjects/{id}/students` — ученики предмета (добавление/редактирование/удаление; ученик — общая сущность, может состоять в нескольких предметах)

## Примечания

- CORS уже настроен на `http://localhost:4200` (меняется в `server/appsettings.json`, ключ `Cors:AllowedOrigins`).
- Таблицы создаются при старте сервера (`CREATE TABLE IF NOT EXISTS`), так что отдельно `create.sql` запускать не обязательно.
