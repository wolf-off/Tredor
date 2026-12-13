-- ============================================================
-- 0004: attendance_day.photo_path — JPEG-фото дня
-- Применяется автоматически при старте сервера (server/Program.cs).
-- ============================================================
ALTER TABLE attendance_day ADD COLUMN IF NOT EXISTS photo_path TEXT;
