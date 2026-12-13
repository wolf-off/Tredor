-- ============================================================
-- 0007: ответ без связи со студентом + данные отправителя письма
-- Применяется автоматически при старте сервера (server/Program.cs).
-- ============================================================
ALTER TABLE response ALTER COLUMN student_id DROP NOT NULL;
ALTER TABLE response ADD COLUMN IF NOT EXISTS sender_name TEXT;
ALTER TABLE response ADD COLUMN IF NOT EXISTS sender_email TEXT;

ALTER TABLE response DROP CONSTRAINT IF EXISTS response_student_id_fkey;
ALTER TABLE response ADD CONSTRAINT response_student_id_fkey
    FOREIGN KEY (student_id) REFERENCES student(id) ON DELETE SET NULL;
