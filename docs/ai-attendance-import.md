# Сценарий: ИИ при импорте посещаемости

Страница: `app/src/app/subjects/attendance.*` (Angular).
Сервер: `server/Controllers/AttendanceController.cs`.

ИИ (YandexGPT) используется для **распознавания имён учеников по фотографии**
через serverless workflow Yandex Cloud. Сам импорт — детерминированный (парсинг
текста и сопоставление имён), без ИИ.

## Конфигурация

Секция `YandexWorkflow` в `server/appsettings.json`:

- `StartUrl` — URL старта workflow (POST).
- `ExecutionUrl` — префикс URL статуса выполнения (GET; к нему добавляется `executionId`).
- `ApiKey` — ключ API (заголовок `Authorization: Api-Key ...`).

## Поток 1 — распознавание фото

Эндпоинт: `POST /api/subjects/{subjectId}/attendance/recognize`.

1. Клиент выбирает JPEG-файлы, для каждого:
   - сжимает до ~300 КБ (canvas), получает base64;
   - шлёт base64 на эндпоинт `recognize`.
2. Сервер (`AttendanceController.Recognize`):
   - собирает список зачисленных учеников (`enrollment` + `student`) в виде строк
     «ФИО» (по одному на строку) — это подсказка модели;
   - вызывает `RunWorkflowAsync`:
     - `POST StartUrl` с телом `{ img_base64, list }`;
     - получает `executionId`;
     - в цикле каждые 3 с (до 120 с) делает `GET ExecutionUrl + executionId`;
     - по статусу `COMPLETED/SUCCEEDED/...` или по наличию `result`/`error` в JSON
       понимает, что выполнение завершено;
   - извлекает из JSON результат — массив строк `lines` (распознанные имена),
     рекурсивно ищет поле `lines` или вложенные JSON-строки (`CollectLines`).
3. Результат возвращается как `{ lines: [...] }`. Клиент складывает строки всех
   фото в `importText` (textarea).

Ошибки workflow → HTTP 502 с текстом.

## Поток 2 — импорт (создание дня)

Эндпоинт: `POST /api/subjects/{subjectId}/attendance/import`.

Тело: `{ text, day?, photoBase64? }` (`ImportAttendanceDto`).

1. Сервер разбивает `text` на строки — каждая строка = один **присутствовавший** ученик.
2. Для каждой строки:
   - `ImportUtil.NameTokens(line)` разбирает имя;
   - ищет совпадение среди зачисленных учеников (`ImportUtil.NameMatches` —
     все токены запроса должны присутствовать в ФИО ученика);
   - 0 совпадений → ошибка «Студент не найден»;
   - >1 совпадение → ошибка «Неоднозначно»;
   - ровно 1 → ученик добавляется в `presentIds`.
3. Если есть ошибки — импорт не выполняется, возвращается список ошибок.
4. Если передан `photoBase64` — сохраняется фото `Data/Attendance/<subject.folder|subject.id>/<day>.jpeg`
   (валидация JPEG-сигнатуры).
5. Создаётся `attendance_day` (с `photo_path`).
6. Для **всех** зачисленных учеников создаётся `attendance_record`:
   `present = presentIds.Contains(studentId)` (присутствовавшие — из текста, остальные — отсутствовали).
7. Возвращается итог: `{ dayId, day, present, absent, errors }`.

## Ключевые точки для изменений

- Формат запроса/ответа workflow (поля `img_base64`, `list`, `lines`) — в
  `RunWorkflowAsync` / `ExtractLines`.
- Сопоставление имён — `server/Util/ImportUtil.cs` (`NameTokens`, `NameMatches`).
- Сжатие фото на клиенте — `attendance.ts` (`compressToMaxBytes`).
- Хранение фото — `AttendanceController.SavePhotoAsync` и `AttendanceBaseDir()`.
