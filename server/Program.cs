using System.Text;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Services;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<SyncService>();

builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
    {
        npgsql.MapEnum<WorkType>("work_type_enum", "public");
        npgsql.MapEnum<BlockType>("block_type_enum", "public");
        npgsql.MapEnum<ParseStatus>("parse_status_enum", "public");
        npgsql.MapEnum<SendStatus>("send_status_enum", "public");
        npgsql.MapEnum<ArtifactSource>("artifact_source_enum", "public");
    }));

var corsOrigins = builder.Configuration["Cors:AllowedOrigins"] ?? "http://localhost:4200";
builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular", policy =>
        policy.WithOrigins(corsOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("Angular");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.ExecuteSqlRawAsync(
        """
        CREATE TABLE IF NOT EXISTS subject (
            id          BIGSERIAL   PRIMARY KEY,
            name        TEXT        NOT NULL,
            folder      TEXT,
            sync        BOOLEAN     NOT NULL DEFAULT FALSE,
            description TEXT,
            created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
        );

        DO $$
        BEGIN
            IF EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'subject' AND column_name = 'code'
            ) AND NOT EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'subject' AND column_name = 'folder'
            ) THEN
                ALTER TABLE subject RENAME COLUMN code TO folder;
            END IF;
        END
        $$;

        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'subject' AND column_name = 'sync'
            ) THEN
                ALTER TABLE subject ADD COLUMN sync BOOLEAN NOT NULL DEFAULT FALSE;
            END IF;
        END
        $$;

        CREATE TABLE IF NOT EXISTS student (
            id          BIGSERIAL   PRIMARY KEY,
            full_name   TEXT,
            email       TEXT,
            external_id TEXT,
            created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
            CONSTRAINT uq_student_email UNIQUE (email)
        );

        DO $$
        BEGIN
            IF EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'student' AND column_name = 'full_name'
                  AND is_nullable = 'NO'
            ) THEN
                ALTER TABLE student ALTER COLUMN full_name DROP NOT NULL;
            END IF;
        END
        $$;

        DO $$
        BEGIN
            IF EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'student' AND column_name = 'email'
                  AND is_nullable = 'NO'
            ) THEN
                ALTER TABLE student ALTER COLUMN email DROP NOT NULL;
            END IF;
        END
        $$;

        CREATE TABLE IF NOT EXISTS enrollment (
            id          BIGSERIAL PRIMARY KEY,
            subject_id  BIGINT    NOT NULL REFERENCES subject(id) ON DELETE CASCADE,
            student_id  BIGINT    NOT NULL REFERENCES student(id) ON DELETE CASCADE,
            enrolled_at DATE      NOT NULL DEFAULT CURRENT_DATE,
            CONSTRAINT uq_enrollment UNIQUE (subject_id, student_id)
        );

        DO $$
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'work_type_enum') THEN
                CREATE TYPE work_type_enum AS ENUM ('homework', 'lab');
            END IF;
        END
        $$;

        DO $$
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'block_type_enum') THEN
                CREATE TYPE block_type_enum AS ENUM ('text', 'chart', 'code');
            END IF;
        END
        $$;

        CREATE TABLE IF NOT EXISTS work (
            id                    BIGSERIAL      PRIMARY KEY,
            subject_id            BIGINT         NOT NULL REFERENCES subject(id) ON DELETE CASCADE,
            type                  work_type_enum NOT NULL,
            title                 TEXT           NOT NULL,
            statement             TEXT           NOT NULL,
            how_to_check          TEXT           NOT NULL,
            due_at                DATE           NOT NULL,
            email_subject_keyword TEXT           NOT NULL,
            sync                  BOOLEAN        NOT NULL DEFAULT FALSE,
            description           TEXT,
            created_at            TIMESTAMPTZ    NOT NULL DEFAULT now()
        );

        DO $$
        BEGIN
            IF EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'work' AND column_name = 'due_at'
                  AND data_type <> 'date'
            ) THEN
                ALTER TABLE work ALTER COLUMN due_at TYPE date USING due_at::date;
            END IF;
        END
        $$;

        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'work' AND column_name = 'sync'
            ) THEN
                ALTER TABLE work ADD COLUMN sync BOOLEAN NOT NULL DEFAULT FALSE;
            END IF;
        END
        $$;

        CREATE TABLE IF NOT EXISTS work_key_field (
            id          BIGSERIAL PRIMARY KEY,
            work_id     BIGINT    NOT NULL REFERENCES work(id) ON DELETE CASCADE,
            name        TEXT      NOT NULL,
            description TEXT,
            sort_order  INT       NOT NULL DEFAULT 0,
            CONSTRAINT uq_work_key_field_name UNIQUE (work_id, name),
            CONSTRAINT uq_work_key_field_id_work UNIQUE (id, work_id),
            CONSTRAINT chk_work_key_field_name_fmt
                CHECK (name ~ '^[a-zA-Z_][a-zA-Z0-9_]*$')
        );

        CREATE TABLE IF NOT EXISTS required_block (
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

        CREATE INDEX IF NOT EXISTS idx_enrollment_student ON enrollment(student_id);
        CREATE INDEX IF NOT EXISTS idx_work_subject       ON work(subject_id);
        CREATE INDEX IF NOT EXISTS idx_work_due_at        ON work(due_at);
        CREATE INDEX IF NOT EXISTS idx_work_email_keyword ON work(email_subject_keyword);

        DO $$
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'parse_status_enum') THEN
                CREATE TYPE parse_status_enum AS ENUM ('pending', 'parsing', 'parsed', 'failed');
            END IF;
        END
        $$;

        DO $$
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'send_status_enum') THEN
                CREATE TYPE send_status_enum AS ENUM ('not_sent', 'sent', 'failed');
            END IF;
        END
        $$;

        DO $$
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM pg_type WHERE typname = 'artifact_source_enum') THEN
                CREATE TYPE artifact_source_enum AS ENUM ('zip', 'git');
            END IF;
        END
        $$;

        CREATE TABLE IF NOT EXISTS response (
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
            parse_status       parse_status_enum NOT NULL DEFAULT 'pending',
            parse_error        TEXT,
            formation_error    TEXT,
            sending_error      TEXT,
            send_status        send_status_enum  NOT NULL DEFAULT 'not_sent',
            sent_at            TIMESTAMPTZ,
            CONSTRAINT uq_response_email UNIQUE (work_id, student_id, original_email_ref),
            CONSTRAINT chk_response_parse_error CHECK ((parse_status = 'failed') = (parse_error IS NOT NULL)),
            CONSTRAINT chk_response_sending_error CHECK ((send_status = 'failed') = (sending_error IS NOT NULL)),
            CONSTRAINT chk_response_sent_consistency CHECK (
                send_status <> 'sent'
                OR (formation_error IS NULL AND sent_at IS NOT NULL)
            )
        );

        ALTER TABLE response ALTER COLUMN student_id DROP NOT NULL;
        ALTER TABLE response ADD COLUMN IF NOT EXISTS sender_name TEXT;
        ALTER TABLE response ADD COLUMN IF NOT EXISTS sender_email TEXT;
        ALTER TABLE response ADD COLUMN IF NOT EXISTS eml_path TEXT;
        ALTER TABLE response ADD COLUMN IF NOT EXISTS agent_remarks TEXT;
        ALTER TABLE response DROP CONSTRAINT IF EXISTS response_student_id_fkey;
        ALTER TABLE response ADD CONSTRAINT response_student_id_fkey
            FOREIGN KEY (student_id) REFERENCES student(id) ON DELETE SET NULL;

        CREATE TABLE IF NOT EXISTS response_artifact (
            id                BIGSERIAL            PRIMARY KEY,
            response_id       BIGINT               NOT NULL REFERENCES response(id) ON DELETE CASCADE,
            required_block_id BIGINT               NOT NULL REFERENCES required_block(id) ON DELETE CASCADE,
            type              block_type_enum      NOT NULL,
            source            artifact_source_enum,
            text_content      TEXT,
            attachment_name   TEXT,
            zip_name          TEXT,
            zip_inner_path    TEXT,
            repo_url          TEXT,
            repo_file_path    TEXT,
            commit_ref        TEXT,
            language          TEXT,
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
            CONSTRAINT chk_artifact_parse_error CHECK ((parse_status = 'failed') = (parse_error IS NOT NULL))
        );

        CREATE TABLE IF NOT EXISTS work_key_field_value (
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
        CREATE INDEX IF NOT EXISTS idx_wkfv_work_student ON work_key_field_value(work_id, student_id);

        CREATE TABLE IF NOT EXISTS attendance_day (
            id         BIGSERIAL   PRIMARY KEY,
            subject_id BIGINT      NOT NULL REFERENCES subject(id) ON DELETE CASCADE,
            day        DATE        NOT NULL,
            photo_path TEXT,
            created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
            CONSTRAINT uq_attendance_day UNIQUE (subject_id, day)
        );

        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_schema = 'public' AND table_name = 'attendance_day' AND column_name = 'photo_path'
            ) THEN
                ALTER TABLE attendance_day ADD COLUMN photo_path TEXT;
            END IF;
        END
        $$;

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

        INSERT INTO sync_status (id) VALUES (1) ON CONFLICT (id) DO NOTHING;

        UPDATE sync_status
        SET running = FALSE,
            finished_at = COALESCE(finished_at, now())
        WHERE running = TRUE;
        """);
}

app.Run();
