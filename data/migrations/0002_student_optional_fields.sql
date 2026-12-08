-- ============================================================
-- 0002: student.full_name, student.email → optional
-- Применяется автоматически при старте сервера (server/Program.cs).
-- ============================================================
ALTER TABLE student ALTER COLUMN full_name DROP NOT NULL;
ALTER TABLE student ALTER COLUMN email DROP NOT NULL;
