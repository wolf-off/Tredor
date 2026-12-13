-- ============================================================
-- 0003: журнал посещаемости (attendance_day, attendance_record)
-- Применяется автоматически при старте сервера (server/Program.cs).
-- ============================================================
CREATE TABLE IF NOT EXISTS attendance_day (
    id         BIGSERIAL   PRIMARY KEY,
    subject_id BIGINT      NOT NULL REFERENCES subject(id) ON DELETE CASCADE,
    day        DATE        NOT NULL,
    photo_path TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT uq_attendance_day UNIQUE (subject_id, day)
);

CREATE INDEX IF NOT EXISTS idx_attendance_day_subject ON attendance_day(subject_id);

CREATE TABLE IF NOT EXISTS attendance_record (
    id         BIGSERIAL PRIMARY KEY,
    day_id     BIGINT    NOT NULL REFERENCES attendance_day(id) ON DELETE CASCADE,
    student_id BIGINT    NOT NULL REFERENCES student(id) ON DELETE CASCADE,
    present    BOOLEAN   NOT NULL DEFAULT TRUE,
    CONSTRAINT uq_attendance_record UNIQUE (day_id, student_id)
);

CREATE INDEX IF NOT EXISTS idx_attendance_record_day     ON attendance_record(day_id);
CREATE INDEX IF NOT EXISTS idx_attendance_record_student ON attendance_record(student_id);
