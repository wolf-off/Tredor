-- ============================================================
-- 0009: журнал работы агента — тексты файлов и итоговый ответ
-- Применяется автоматически при старте сервера (server/Program.cs).
-- ============================================================
CREATE TABLE IF NOT EXISTS agent_file_text (
    id               BIGSERIAL   PRIMARY KEY,
    response_id      BIGINT      NOT NULL REFERENCES response(id) ON DELETE CASCADE,
    attachment_index INT         NOT NULL,
    file_name        TEXT,
    content_type     TEXT,
    text             TEXT        NOT NULL,
    created_at       TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS agent_answer (
    id          BIGSERIAL   PRIMARY KEY,
    response_id BIGINT      NOT NULL REFERENCES response(id) ON DELETE CASCADE,
    text        TEXT        NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_agent_file_text_response ON agent_file_text(response_id);
CREATE INDEX IF NOT EXISTS idx_agent_answer_response     ON agent_answer(response_id);
