-- ============================================================
-- 0006: статус синхронизации (настройки почты — в appsettings.json, секция Imap)
-- Применяется автоматически при старте сервера (server/Program.cs).
-- ============================================================
CREATE TABLE IF NOT EXISTS sync_status (
    id                BIGINT PRIMARY KEY DEFAULT 1,
    running           BOOLEAN     NOT NULL DEFAULT FALSE,
    started_at        TIMESTAMPTZ,
    finished_at       TIMESTAMPTZ,
    created_count     INT         NOT NULL DEFAULT 0,
    not_created_count INT         NOT NULL DEFAULT 0,
    error             TEXT,
    CONSTRAINT chk_sync_status_singleton CHECK (id = 1)
);

INSERT INTO sync_status (id) VALUES (1) ON CONFLICT (id) DO NOTHING;
