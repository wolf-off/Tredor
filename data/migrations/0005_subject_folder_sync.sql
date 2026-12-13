-- ============================================================
-- 0005: subject.code → folder; флаги синхронизации subject.sync / work.sync
-- Применяется автоматически при старте сервера (server/Program.cs).
-- ============================================================
ALTER TABLE subject RENAME COLUMN code TO folder;
ALTER TABLE subject ADD COLUMN IF NOT EXISTS sync BOOLEAN NOT NULL DEFAULT FALSE;
ALTER TABLE work ADD COLUMN IF NOT EXISTS sync BOOLEAN NOT NULL DEFAULT FALSE;
