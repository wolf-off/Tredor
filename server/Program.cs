using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
    {
        npgsql.MapEnum<WorkType>("work_type_enum", "public");
        npgsql.MapEnum<BlockType>("block_type_enum", "public");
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
            code        TEXT,
            description TEXT,
            created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
        );

        CREATE TABLE IF NOT EXISTS student (
            id          BIGSERIAL   PRIMARY KEY,
            full_name   TEXT        NOT NULL,
            email       TEXT        NOT NULL,
            external_id TEXT,
            created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
            CONSTRAINT uq_student_email UNIQUE (email)
        );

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
        """);
}

app.Run();
