# Subjects CRUD

Angular-приложение + .NET Web API. Предметы (`subject`) со списком работ (`work`) и учениками (`student` через `enrollment`).

## Структура

- `server/` — ASP.NET Core Web API (.NET 10, EF Core + Npgsql)
- `app/` — Angular 20 SPA
- `data/create.sql` — полный DDL базы

## Требования

- .NET SDK 10
- Node.js 20+ и npm
- PostgreSQL (таблицы `subject`, `student`, `enrollment`, `work` и тип `work_type_enum` создаются автоматически при старте сервера, если их нет)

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

- `/api/subjects` — CRUD по предметам
- `/api/subjects/{id}/works`, `/api/works/{id}` — работы предмета (поле `due_at` — только дата)
- `/api/subjects/{id}/key-fields`, `/api/key-fields/{id}` — параметры (ключевые поля работ)
- `/api/subjects/{id}/blocks`, `/api/blocks/{id}` — артефакты (требования к блоку ответа)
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

- `/subjects` — список предметов (создание/просмотр/редактирование/удаление)
- `/subjects/{id}` — страница предмета: работы (CRUD), ниже — параметры и артефакты (CRUD), переход к ученикам
- `/subjects/{id}/students` — ученики предмета (добавление/редактирование/удаление; ученик — общая сущность, может состоять в нескольких предметах)

## Примечания

- CORS уже настроен на `http://localhost:4200` (меняется в `server/appsettings.json`, ключ `Cors:AllowedOrigins`).
- Таблицы создаются при старте сервера (`CREATE TABLE IF NOT EXISTS`), так что отдельно `create.sql` запускать не обязательно.
