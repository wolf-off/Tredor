# Карта сущностей

Источник истины схемы — `data/create.sql`. Сервер при старте применяет идемпотентный
DDL (`server/Program.cs`). Модели EF Core — в `server/Models/`, маппинг — в
`server/Data/AppDbContext.cs`.

## Учебные сущности

### `subject` — учебный предмет

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `name` | TEXT NOT NULL | Название предмета |
| `folder` | TEXT | Имя папки IMAP, из которой читается почта при синхронизации |
| `sync` | BOOLEAN | Включена ли синхронизация почты для предмета |
| `description` | TEXT | Описание |
| `created_at` | TIMESTAMPTZ | |

### `student` — ученик

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `full_name` | TEXT | ФИО |
| `email` | TEXT UNIQUE | Почта (ключ для сопоставления письма с учеником) |
| `external_id` | TEXT | Внешний идентификатор (импорт) |
| `created_at` | TIMESTAMPTZ | |

### `enrollment` — зачисление (ученик ↔ предмет)

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `subject_id` | BIGINT → subject | |
| `student_id` | BIGINT → student | |
| `enrolled_at` | TIMESTAMPTZ | |

Уникальность `(subject_id, student_id)`. Удаление каскадно от предмета и ученика.

### `work` — задание

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `subject_id` | BIGINT → subject | |
| `type` | `work_type_enum` | `homework` / `lab` |
| `title` | TEXT NOT NULL | Название |
| `statement` | TEXT NOT NULL | Постановка задания (подаётся агенту) |
| `how_to_check` | TEXT NOT NULL | Инструкция для проверки (подаётся агенту) |
| `due_at` | DATE | Срок сдачи |
| `email_subject_keyword` | TEXT NOT NULL | Ключевое слово в теме письма — привязка письма к заданию |
| `sync` | BOOLEAN | Участвует ли задание в синхронизации |
| `description` | TEXT | |
| `created_at` | TIMESTAMPTZ | |

### `work_key_field` — параметр задания (плейсхолдер)

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `work_id` | BIGINT → work | |
| `name` | TEXT NOT NULL | Имя параметра (`^[a-zA-Z_][a-zA-Z0-9_]*$`) |
| `description` | TEXT | |
| `sort_order` | INT | Порядок отображения |

### `work_key_field_value` — значение параметра для ученика

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `work_id` | BIGINT | Денормализованный work_id |
| `student_id` | BIGINT | Ученик |
| `work_key_field_id` | BIGINT | Ссылка на `work_key_field` |
| `value` | TEXT NOT NULL | Назначенное значение |

### `required_block` — требование к блоку ответа (артефакт)

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `work_id` | BIGINT → work | |
| `name` | TEXT NOT NULL | Название блока |
| `block_type` | `block_type_enum` | `text` / `chart` / `code` |
| `language` | TEXT | Язык (для `code`) |
| `is_required` | BOOLEAN | Обязательный ли блок |
| `is_unique` | BOOLEAN | |
| `comment` | TEXT | |

## Сущности ответа

### `response` — ответ ученика (входящее письмо)

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `work_id` | BIGINT → work (CASCADE) | Задание |
| `student_id` | BIGINT → student (SET NULL) | Ученик; NULL — «осиротевший» ответ |
| `sender_name` | TEXT | ФИО отправителя из письма (если ученик не связан) |
| `sender_email` | TEXT | Почта отправителя из письма |
| `eml_path` | TEXT | Относительный путь к сохранённому `.eml` в `Data/Works` |
| `original_email_ref` | TEXT | Уникальный идентификатор письма (Message-ID / `folder:uid`) |
| `email_subject` | TEXT | Тема письма |
| `normalized_subject` | TEXT | Тема без `Re:`/`Fwd:`/`Ответ:` — ключ группировки цепочки |
| `matched_keyword` | TEXT | Ключевое слово, по которому письмо привязано к заданию |
| `received_at` | TIMESTAMPTZ | Дата получения |
| `remarks` | TEXT | Ответ ученику — окончательный текст, отправляемый ученику |
| `agent_remarks` | TEXT | Ответ железяки — черновик, сформированный агентом |
| `notes` | TEXT | Личные заметки преподавателя |
| `parse_status` | `parse_status_enum` | `pending` / `parsing` / `parsed` / `failed` |
| `parse_error` | TEXT | |
| `formation_error` | TEXT | |
| `sending_error` | TEXT | |
| `send_status` | `send_status_enum` | `not_sent` / `sent` / `failed` |
| `sent_at` | TIMESTAMPTZ | |

Уникальность `(work_id, student_id, original_email_ref)`.

### `response_artifact` — распарсенный артефакт ответа

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `response_id` | BIGINT → response (CASCADE) | |
| `required_block_id` | BIGINT → required_block (CASCADE) | К какому блоку относится |
| `type` | `block_type_enum` | |
| `source` | `artifact_source_enum` | `zip` / `git` |
| `text_content` | TEXT | Для текстового блока |
| `attachment_name` | TEXT | Имя вложения |
| `zip_name` / `zip_inner_path` | TEXT | Для кода из архива |
| `repo_url` / `repo_file_path` / `commit_ref` | TEXT | Для кода из git |
| `language` | TEXT | |
| `parse_status` | `parse_status_enum` | |
| `parse_error` | TEXT | |

## Сущности посещаемости

### `attendance_day` — день посещаемости

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `subject_id` | BIGINT → subject (CASCADE) | |
| `day` | DATE | Дата дня |
| `photo_path` | TEXT | Относительный путь к фото в `Data/Attendance` |
| `created_at` | TIMESTAMPTZ | |

Уникальность `(subject_id, day)`.

### `attendance_record` — отметка о посещаемости

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `day_id` | BIGINT → attendance_day (CASCADE) | |
| `student_id` | BIGINT → student (CASCADE) | |
| `present` | BOOLEAN | `TRUE` — присутствовал (+), `FALSE` — отсутствовал (−) |

Уникальность `(day_id, student_id)`.

## Служебные сущности

### `sync_status` — статус/результат синхронизации (одна строка, id = 1)

| Поле | Тип | Назначение |
|------|-----|------------|
| `running` | BOOLEAN | Идёт ли синхронизация |
| `started_at` / `finished_at` | TIMESTAMPTZ | |
| `created_count` | INT | Сколько ответов создано |
| `not_created_count` | INT | Сколько писем осталось без ответа |
| `error` | TEXT | |

### `agent_file_text` — текст файла, отправленный агенту

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `response_id` | BIGINT → response (CASCADE) | |
| `attachment_index` | INT | Индекс вложения в `.eml` |
| `file_name` | TEXT | |
| `content_type` | TEXT | MIME-тип |
| `text` | TEXT NOT NULL | Извлечённый текст (PDF/DOCX/text) |
| `created_at` | TIMESTAMPTZ | |

### `agent_answer` — итоговый ответ агента

| Поле | Тип | Назначение |
|------|-----|------------|
| `id` | BIGSERIAL PK | |
| `response_id` | BIGINT → response (CASCADE) | |
| `text` | TEXT NOT NULL | Ответ агента |
| `created_at` | TIMESTAMPTZ | |

## Enumerations (типы PostgreSQL)

- `work_type_enum` — `homework`, `lab`.
- `block_type_enum` — `text`, `chart`, `code`.
- `parse_status_enum` — `pending`, `parsing`, `parsed`, `failed`.
- `send_status_enum` — `not_sent`, `sent`, `failed`.
- `artifact_source_enum` — `zip`, `git`.
