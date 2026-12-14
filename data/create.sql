-- ============================================================
-- PostgreSQL DDL: предметы, работы, ответы, цепочки, артефакты
-- ============================================================
BEGIN;

-- ------------------------------------------------------------
-- Очистка (порядок важен: view → trigger → function → tables → types)
-- ------------------------------------------------------------
DROP VIEW   IF EXISTS v_response_chain;
DROP TRIGGER IF EXISTS trg_artifact_uniqueness ON response_artifact;
DROP FUNCTION IF EXISTS fn_check_artifact_uniqueness();
DROP TABLE  IF EXISTS agent_answer            CASCADE;
DROP TABLE  IF EXISTS agent_file_text         CASCADE;
DROP TABLE  IF EXISTS sync_status             CASCADE;
DROP TABLE  IF EXISTS response_artifact       CASCADE;
DROP TABLE  IF EXISTS response                CASCADE;
DROP TABLE  IF EXISTS required_block          CASCADE;
DROP TABLE  IF EXISTS work_student_snapshot   CASCADE;
DROP TABLE  IF EXISTS work_key_field_value    CASCADE;
DROP TABLE  IF EXISTS work_key_field          CASCADE;
DROP TABLE  IF EXISTS work                    CASCADE;
DROP TABLE  IF EXISTS attendance_record       CASCADE;
DROP TABLE  IF EXISTS attendance_day          CASCADE;
DROP TABLE  IF EXISTS enrollment              CASCADE;
DROP TABLE  IF EXISTS student                 CASCADE;
DROP TABLE  IF EXISTS subject                 CASCADE;

DROP TYPE IF EXISTS send_status_enum;
DROP TYPE IF EXISTS parse_status_enum;
DROP TYPE IF EXISTS artifact_source_enum;
DROP TYPE IF EXISTS block_type_enum;
DROP TYPE IF EXISTS work_type_enum;

-- ------------------------------------------------------------
-- ENUM-типы
-- ------------------------------------------------------------
CREATE TYPE work_type_enum       AS ENUM ('homework', 'lab');         -- домашняя / лабораторная
CREATE TYPE block_type_enum      AS ENUM ('text', 'chart', 'code');   -- текст / график / код
CREATE TYPE artifact_source_enum AS ENUM ('zip', 'git');              -- источник кода
CREATE TYPE parse_status_enum    AS ENUM ('pending', 'parsing', 'parsed', 'failed');
CREATE TYPE send_status_enum     AS ENUM ('not_sent', 'sent', 'failed');

-- ------------------------------------------------------------
-- 1. Предмет (курс)
-- ------------------------------------------------------------
CREATE TABLE subject (
    id          BIGSERIAL   PRIMARY KEY,
    name        TEXT        NOT NULL,
    folder      TEXT,
    sync        BOOLEAN     NOT NULL DEFAULT FALSE,
    description TEXT,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ------------------------------------------------------------
-- 2. Ученик
-- ------------------------------------------------------------
CREATE TABLE student (
    id          BIGSERIAL   PRIMARY KEY,
    full_name   TEXT,
    email       TEXT,
    external_id TEXT,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT uq_student_email UNIQUE (email)
);

-- ------------------------------------------------------------
-- 3. Зачисление (Предмет × Ученик) — обязательный список на курсе
-- ------------------------------------------------------------
CREATE TABLE enrollment (
    id          BIGSERIAL PRIMARY KEY,
    subject_id  BIGINT    NOT NULL REFERENCES subject(id) ON DELETE CASCADE,
    student_id  BIGINT    NOT NULL REFERENCES student(id) ON DELETE CASCADE,
    enrolled_at DATE      NOT NULL DEFAULT CURRENT_DATE,
    CONSTRAINT uq_enrollment UNIQUE (subject_id, student_id)
);
CREATE INDEX idx_enrollment_student ON enrollment(student_id);

-- ------------------------------------------------------------
-- 4. Работа
-- ------------------------------------------------------------
CREATE TABLE work (
    id                    BIGSERIAL      PRIMARY KEY,
    subject_id            BIGINT         NOT NULL REFERENCES subject(id) ON DELETE CASCADE,
    type                  work_type_enum NOT NULL,
    title                 TEXT           NOT NULL,
    statement             TEXT           NOT NULL,   -- постановка + шаблон с {{...}}
    how_to_check          TEXT           NOT NULL,   -- как проверять
    due_at                DATE           NOT NULL,   -- срок сдачи (обязателен; считается до 23:59:59 этого дня)
    email_subject_keyword TEXT           NOT NULL,   -- ключевое слово темы письма
    sync                  BOOLEAN        NOT NULL DEFAULT FALSE,
    description           TEXT,
    created_at            TIMESTAMPTZ    NOT NULL DEFAULT now()
);
CREATE INDEX idx_work_subject       ON work(subject_id);
CREATE INDEX idx_work_due_at        ON work(due_at);
CREATE INDEX idx_work_email_keyword ON work(email_subject_keyword);

-- ------------------------------------------------------------
-- 5. Ключевое поле (определение плейсхолдера, опционально)
-- ------------------------------------------------------------
CREATE TABLE work_key_field (
    id          BIGSERIAL PRIMARY KEY,
    work_id     BIGINT    NOT NULL REFERENCES work(id) ON DELETE CASCADE,
    name        TEXT      NOT NULL,
    description TEXT,
    sort_order  INT       NOT NULL DEFAULT 0,
    CONSTRAINT uq_work_key_field_name   UNIQUE (work_id, name),
    CONSTRAINT uq_work_key_field_id_work UNIQUE (id, work_id),
    CONSTRAINT chk_work_key_field_name_fmt
        CHECK (name ~ '^[a-zA-Z_][a-zA-Z0-9_]*$')
);

-- ------------------------------------------------------------
-- 6. Значение ключевого поля (Работа × Ученик × Поле)
-- ------------------------------------------------------------
CREATE TABLE work_key_field_value (
    id                BIGSERIAL PRIMARY KEY,
    work_id           BIGINT    NOT NULL,
    student_id        BIGINT    NOT NULL REFERENCES student(id) ON DELETE CASCADE,
    work_key_field_id BIGINT    NOT NULL,
    value             TEXT      NOT NULL,
    CONSTRAINT fk_wkfv_key_field
        FOREIGN KEY (work_key_field_id, work_id)
        REFERENCES work_key_field(id, work_id) ON DELETE CASCADE,
    CONSTRAINT fk_wkfv_work
        FOREIGN KEY (work_id) REFERENCES work(id) ON DELETE CASCADE,
    CONSTRAINT uq_wkfv UNIQUE (work_id, student_id, work_key_field_id)
);
CREATE INDEX idx_wkfv_work_student ON work_key_field_value(work_id, student_id);

-- ------------------------------------------------------------
-- 7. Снапшот итоговой постановки (Работа × Ученик)
-- ------------------------------------------------------------
CREATE TABLE work_student_snapshot (
    id         BIGSERIAL   PRIMARY KEY,
    work_id    BIGINT      NOT NULL REFERENCES work(id) ON DELETE CASCADE,
    student_id BIGINT      NOT NULL REFERENCES student(id) ON DELETE CASCADE,
    final_text TEXT        NOT NULL,
    formed_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT uq_snapshot UNIQUE (work_id, student_id)
);

-- ------------------------------------------------------------
-- 8. Требование к блоку ответа
--    name      — имя блока ("Текст письма", "График", "Алгоритм сортировки")
--    is_unique — TRUE: не более одного артефакта такого блока в ответе
-- ------------------------------------------------------------
CREATE TABLE required_block (
    id          BIGSERIAL       PRIMARY KEY,
    work_id     BIGINT          NOT NULL REFERENCES work(id) ON DELETE CASCADE,
    name        TEXT            NOT NULL,
    block_type  block_type_enum NOT NULL,
    language    TEXT,
    is_required BOOLEAN         NOT NULL DEFAULT TRUE,
    is_unique   BOOLEAN         NOT NULL DEFAULT TRUE,
    comment     TEXT,
    CONSTRAINT uq_required_block_name UNIQUE (work_id, name),
    CONSTRAINT chk_required_block_lang CHECK (
        (block_type = 'code' AND language IS NOT NULL) OR
        (block_type <> 'code' AND language IS NULL)
    )
);

-- ------------------------------------------------------------
-- 9. Ответ (одна итерация цепочки)
-- ------------------------------------------------------------
CREATE TABLE response (
    id                 BIGSERIAL         PRIMARY KEY,
    work_id            BIGINT            NOT NULL REFERENCES work(id) ON DELETE CASCADE,
    student_id         BIGINT            REFERENCES student(id) ON DELETE SET NULL,
    sender_name        TEXT,
    sender_email       TEXT,
    eml_path           TEXT,
    original_email_ref TEXT              NOT NULL,
    email_subject      TEXT              NOT NULL,
    normalized_subject TEXT              NOT NULL,
    matched_keyword    TEXT              NOT NULL,
    received_at        TIMESTAMPTZ       NOT NULL DEFAULT now(),
    remarks            TEXT,
    agent_remarks      TEXT,
    notes              TEXT,

    -- разбор входящего письма
    parse_status       parse_status_enum NOT NULL DEFAULT 'pending',
    parse_error        TEXT,

    -- формирование и отправка исходящего письма-ответа
    formation_error    TEXT,
    sending_error      TEXT,
    send_status        send_status_enum  NOT NULL DEFAULT 'not_sent',
    sent_at            TIMESTAMPTZ,

    CONSTRAINT uq_response_email UNIQUE (work_id, student_id, original_email_ref),
    CONSTRAINT chk_response_parse_error
        CHECK ((parse_status = 'failed') = (parse_error IS NOT NULL)),
    CONSTRAINT chk_response_sending_error
        CHECK ((send_status = 'failed') = (sending_error IS NOT NULL)),
    CONSTRAINT chk_response_sent_consistency
        CHECK (
            send_status <> 'sent'
            OR (formation_error IS NULL AND sent_at IS NOT NULL)
        )
);
CREATE INDEX idx_response_chain       ON response(work_id, student_id, normalized_subject, received_at);
CREATE INDEX idx_response_status      ON response(parse_status);
CREATE INDEX idx_response_send_status ON response(send_status);

-- ------------------------------------------------------------
-- 10. Артефакт ответа (распарсенный фрагмент)
-- ------------------------------------------------------------
CREATE TABLE response_artifact (
    id                BIGSERIAL            PRIMARY KEY,
    response_id       BIGINT               NOT NULL REFERENCES response(id) ON DELETE CASCADE,
    required_block_id BIGINT               NOT NULL REFERENCES required_block(id) ON DELETE CASCADE,
    type              block_type_enum      NOT NULL,
    source            artifact_source_enum,
    -- text
    text_content      TEXT,
    -- chart
    attachment_name   TEXT,
    -- code / zip
    zip_name          TEXT,
    zip_inner_path    TEXT,
    -- code / git
    repo_url          TEXT,
    repo_file_path    TEXT,
    commit_ref        TEXT,
    -- code
    language          TEXT,
    -- статус разбора артефакта
    parse_status      parse_status_enum    NOT NULL DEFAULT 'pending',
    parse_error       TEXT,
    CONSTRAINT chk_artifact_shape CHECK (
        (type = 'text'  AND text_content    IS NOT NULL AND source IS NULL) OR
        (type = 'chart' AND attachment_name IS NOT NULL AND source IS NULL) OR
        (type = 'code'  AND language        IS NOT NULL AND source IS NOT NULL AND (
            (source = 'zip' AND zip_name IS NOT NULL AND zip_inner_path IS NOT NULL) OR
            (source = 'git' AND repo_url IS NOT NULL AND repo_file_path IS NOT NULL)
        ))
    ),
    CONSTRAINT chk_artifact_parse_error
        CHECK ((parse_status = 'failed') = (parse_error IS NOT NULL))
);
CREATE INDEX idx_artifact_response ON response_artifact(response_id);
CREATE INDEX idx_artifact_block    ON response_artifact(required_block_id);
CREATE INDEX idx_artifact_status   ON response_artifact(parse_status);

-- ------------------------------------------------------------
-- 11. Триггер: уникальность артефакта, если required_block.is_unique = TRUE
-- ------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_check_artifact_uniqueness()
RETURNS TRIGGER AS $$
DECLARE
    v_is_unique BOOLEAN;
    v_exists    BOOLEAN;
BEGIN
    EXECUTE
        'SELECT is_unique FROM required_block WHERE id = $1'
        INTO v_is_unique
        USING NEW.required_block_id;

    IF v_is_unique THEN
        EXECUTE
            'SELECT EXISTS (
                 SELECT 1 FROM response_artifact
                 WHERE response_id = $1
                   AND required_block_id = $2
                   AND id IS DISTINCT FROM $3
             )'
            INTO v_exists
            USING NEW.response_id, NEW.required_block_id, NEW.id;

        IF v_exists THEN
            RAISE EXCEPTION
                'required_block % is unique; response % already has an artifact for it',
                NEW.required_block_id, NEW.response_id
                USING ERRCODE = 'unique_violation';
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_artifact_uniqueness
BEFORE INSERT OR UPDATE ON response_artifact
FOR EACH ROW EXECUTE FUNCTION fn_check_artifact_uniqueness();

-- ------------------------------------------------------------
-- 12. День посещаемости (Предмет × Дата)
-- ------------------------------------------------------------
CREATE TABLE attendance_day (
    id         BIGSERIAL   PRIMARY KEY,
    subject_id BIGINT      NOT NULL REFERENCES subject(id) ON DELETE CASCADE,
    day        DATE        NOT NULL,
    photo_path TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT uq_attendance_day UNIQUE (subject_id, day)
);
CREATE INDEX idx_attendance_day_subject ON attendance_day(subject_id);

-- ------------------------------------------------------------
-- 13. Запись посещаемости (День × Ученик)
-- ------------------------------------------------------------
CREATE TABLE attendance_record (
    id         BIGSERIAL PRIMARY KEY,
    day_id     BIGINT    NOT NULL REFERENCES attendance_day(id) ON DELETE CASCADE,
    student_id BIGINT    NOT NULL REFERENCES student(id) ON DELETE CASCADE,
    present    BOOLEAN   NOT NULL DEFAULT TRUE,
    CONSTRAINT uq_attendance_record UNIQUE (day_id, student_id)
);
CREATE INDEX idx_attendance_record_day     ON attendance_record(day_id);
CREATE INDEX idx_attendance_record_student ON attendance_record(student_id);

-- ------------------------------------------------------------
-- 14. Статус/результат последней синхронизации — единственная строка (id = 1)
-- ------------------------------------------------------------
CREATE TABLE sync_status (
    id                BIGINT      PRIMARY KEY DEFAULT 1,
    running           BOOLEAN     NOT NULL DEFAULT FALSE,
    started_at        TIMESTAMPTZ,
    finished_at       TIMESTAMPTZ,
    created_count     INT         NOT NULL DEFAULT 0,
    not_created_count INT         NOT NULL DEFAULT 0,
    error             TEXT,
    CONSTRAINT chk_sync_status_singleton CHECK (id = 1)
);

-- ------------------------------------------------------------
-- 15. Тексты файлов, отправленные агенту (tool results)
-- ------------------------------------------------------------
CREATE TABLE agent_file_text (
    id               BIGSERIAL   PRIMARY KEY,
    response_id      BIGINT      NOT NULL REFERENCES response(id) ON DELETE CASCADE,
    attachment_index INT         NOT NULL,
    file_name        TEXT,
    content_type     TEXT,
    text             TEXT        NOT NULL,
    created_at       TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ------------------------------------------------------------
-- 16. Итоговый ответ агента
-- ------------------------------------------------------------
CREATE TABLE agent_answer (
    id          BIGSERIAL   PRIMARY KEY,
    response_id BIGINT      NOT NULL REFERENCES response(id) ON DELETE CASCADE,
    text        TEXT        NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- ------------------------------------------------------------
-- Комментарии
-- ------------------------------------------------------------
COMMENT ON TABLE  subject  IS 'Справочник предметов/курсов';
COMMENT ON COLUMN subject.folder IS 'Папка (каталог) для файлов предмета';
COMMENT ON COLUMN subject.sync   IS 'Флаг синхронизации предмета';
COMMENT ON TABLE  student  IS 'Справочник учеников (глобальный)';
COMMENT ON TABLE  enrollment IS 'Список учеников на курсе; без зачисления работу получить нельзя';

COMMENT ON TABLE  work IS 'Работа (домашняя/лабораторная) в рамках предмета';
COMMENT ON COLUMN work.statement             IS 'Постановка: единое поле — условие задачи + шаблон с {{плейсхолдерами}}';
COMMENT ON COLUMN work.how_to_check          IS 'Методика/критерии проверки';
COMMENT ON COLUMN work.due_at                IS 'Срок сдачи (обязателен)';
COMMENT ON COLUMN work.email_subject_keyword IS 'Ключевое слово: если тема письма содержит его — письмо относится к работе';
COMMENT ON COLUMN work.sync IS 'Флаг синхронизации задания';

COMMENT ON TABLE  work_key_field        IS 'Определения плейсхолдеров (опционально; без них задание одно на всех)';
COMMENT ON TABLE  work_key_field_value  IS 'Значения плейсхолдеров для конкретного ученика';
COMMENT ON TABLE  work_student_snapshot IS 'Что именно увидел ученик (постановка после подстановки)';

COMMENT ON TABLE  required_block IS 'Требование к блоку ответа: имя, тип, язык, обязательность, уникальность';
COMMENT ON COLUMN required_block.name      IS 'Имя блока, например "Алгоритм сортировки"';
COMMENT ON COLUMN required_block.is_unique IS 'TRUE — в ответе допускается максимум один артефакт этого блока';

COMMENT ON TABLE  response IS 'Ответ ученика; цепочка — группировка по (тема письма, ученик)';
COMMENT ON COLUMN response.remarks            IS 'Ответ ученику — окончательный текст, отправляемый ученику';
COMMENT ON COLUMN response.agent_remarks      IS 'Ответ железяки — черновик ответа, сформированный агентом';
COMMENT ON COLUMN response.notes              IS 'Заметки — видит только преподаватель';
COMMENT ON COLUMN response.sender_name        IS 'ФИО отправителя из письма (если студент не найден/не связан)';
COMMENT ON COLUMN response.sender_email       IS 'Почта отправителя из письма (если студент не найден/не связан)';
COMMENT ON COLUMN response.eml_path           IS 'Относительный путь к сохранённому .eml-письму в папке Works';
COMMENT ON COLUMN response.normalized_subject IS 'Тема письма без Re:/Fwd: — ключ группировки цепочки';
COMMENT ON COLUMN response.matched_keyword    IS 'Ключевое слово из work.email_subject_keyword, по которому ответ привязан к работе';
COMMENT ON COLUMN response.parse_status       IS 'Статус разбора входящего письма';
COMMENT ON COLUMN response.parse_error        IS 'Текст ошибки разбора (если parse_status = failed)';
COMMENT ON COLUMN response.formation_error    IS 'Ошибка формирования письма-ответа (NULL = сформировано успешно)';
COMMENT ON COLUMN response.sending_error      IS 'Ошибка отправки письма-ответа (NULL, если отправки не было или она успешна)';
COMMENT ON COLUMN response.send_status        IS 'Статус отправки: not_sent / sent / failed';
COMMENT ON COLUMN response.sent_at            IS 'Момент успешной отправки письма-ответа';

COMMENT ON TABLE  response_artifact IS 'Распарсенные артефакты ответа (текст / график / код)';
COMMENT ON COLUMN response_artifact.required_block_id IS 'Какой блок требования реализует артефакт';
COMMENT ON COLUMN response_artifact.parse_status      IS 'Статус разбора артефакта';
COMMENT ON COLUMN response_artifact.parse_error       IS 'Текст ошибки разбора (если parse_status = failed)';

COMMENT ON TABLE  attendance_day IS 'День, за который фиксируется посещаемость по предмету';
COMMENT ON COLUMN attendance_day.day IS 'Дата дня (уникальна в рамках предмета)';
COMMENT ON COLUMN attendance_day.photo_path IS 'Относительный путь к JPEG-фото дня (если прикреплено при импорте)';

COMMENT ON TABLE  attendance_record IS 'Отметка о посещаемости ученика в конкретный день';
COMMENT ON COLUMN attendance_record.present IS 'TRUE — присутствовал (+), FALSE — отсутствовал (−)';

COMMENT ON TABLE  sync_status IS 'Статус и результат последней синхронизации (единственная строка)';
COMMENT ON COLUMN sync_status.running           IS 'TRUE — синхронизация выполняется сейчас';
COMMENT ON COLUMN sync_status.started_at        IS 'Момент запуска последней синхронизации';
COMMENT ON COLUMN sync_status.finished_at       IS 'Момент завершения последней синхронизации';
COMMENT ON COLUMN sync_status.created_count     IS 'Сколько ответов создано при последней синхронизации';
COMMENT ON COLUMN sync_status.not_created_count IS 'Сколько писем осталось без ответа (не создано)';
COMMENT ON COLUMN sync_status.error             IS 'Текст ошибки, если синхронизация завершилась с ошибкой';

COMMENT ON TABLE  agent_file_text IS 'Текст файла, распарсенный и отправленный агенту при проверке';
COMMENT ON COLUMN agent_file_text.response_id      IS 'Ответ, при проверке которого использовался файл';
COMMENT ON COLUMN agent_file_text.attachment_index IS 'Индекс вложения в .eml';
COMMENT ON COLUMN agent_file_text.file_name        IS 'Имя файла вложения';
COMMENT ON COLUMN agent_file_text.content_type     IS 'MIME-тип вложения';
COMMENT ON COLUMN agent_file_text.text             IS 'Извлечённый текст файла';

COMMENT ON TABLE  agent_answer IS 'Итоговый ответ агента по проверке ответа';
COMMENT ON COLUMN agent_answer.response_id IS 'Ответ, по которому агент сформировал ответ ученику';
COMMENT ON COLUMN agent_answer.text        IS 'Текст ответа агента';

-- ------------------------------------------------------------
-- Вьюха для восстановления цепочек
-- ------------------------------------------------------------
CREATE VIEW v_response_chain AS
SELECT
    r.work_id,
    r.student_id,
    r.normalized_subject AS email_subject,
    ROW_NUMBER() OVER (
        PARTITION BY r.work_id, r.student_id, r.normalized_subject
        ORDER BY r.received_at, r.id
    ) AS position_in_chain,
    r.id             AS response_id,
    r.received_at,
    r.original_email_ref,
    r.remarks,
    r.notes,
    r.parse_status,
    r.parse_error,
    r.formation_error,
    r.sending_error,
    r.send_status,
    r.sent_at
FROM response r;
COMMENT ON VIEW v_response_chain IS 'Цепочка ответов: нумерация внутри (работа, ученик, тема письма)';

COMMIT;