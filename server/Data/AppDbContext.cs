using Microsoft.EntityFrameworkCore;
using SubjectApi.Models;

namespace SubjectApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Work> Works => Set<Work>();
    public DbSet<WorkKeyField> WorkKeyFields => Set<WorkKeyField>();
    public DbSet<RequiredBlock> RequiredBlocks => Set<RequiredBlock>();
    public DbSet<Response> Responses => Set<Response>();
    public DbSet<ResponseArtifact> ResponseArtifacts => Set<ResponseArtifact>();
    public DbSet<WorkKeyFieldValue> WorkKeyFieldValues => Set<WorkKeyFieldValue>();
    public DbSet<AttendanceDay> AttendanceDays => Set<AttendanceDay>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<SyncStatus> SyncStatuses => Set<SyncStatus>();
    public DbSet<AgentFileText> AgentFileTexts => Set<AgentFileText>();
    public DbSet<AgentAnswer> AgentAnswers => Set<AgentAnswer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Subject>(entity =>
        {
            entity.ToTable("subject");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.Name)
                .HasColumnName("name")
                .IsRequired();
            entity.Property(x => x.Folder)
                .HasColumnName("folder");
            entity.Property(x => x.Sync)
                .HasColumnName("sync");
            entity.Property(x => x.Description)
                .HasColumnName("description");
            entity.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("now()")
                .ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("student");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.FullName)
                .HasColumnName("full_name");
            entity.Property(x => x.Email)
                .HasColumnName("email");
            entity.Property(x => x.ExternalId)
                .HasColumnName("external_id");
            entity.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("now()")
                .ValueGeneratedOnAdd();
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.ToTable("enrollment");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.SubjectId)
                .HasColumnName("subject_id");
            entity.Property(x => x.StudentId)
                .HasColumnName("student_id");
            entity.Property(x => x.EnrolledAt)
                .HasColumnName("enrolled_at");

            entity.HasOne(x => x.Subject)
                .WithMany()
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.SubjectId, x.StudentId }).IsUnique();
        });

        modelBuilder.Entity<Work>(entity =>
        {
            entity.ToTable("work");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.SubjectId)
                .HasColumnName("subject_id");
            entity.Property(x => x.Type)
                .HasColumnName("type")
                .HasColumnType("work_type_enum");
            entity.Property(x => x.Title)
                .HasColumnName("title")
                .IsRequired();
            entity.Property(x => x.Statement)
                .HasColumnName("statement")
                .IsRequired();
            entity.Property(x => x.HowToCheck)
                .HasColumnName("how_to_check")
                .IsRequired();
            entity.Property(x => x.DueAt)
                .HasColumnName("due_at")
                .HasColumnType("date");
            entity.Property(x => x.EmailSubjectKeyword)
                .HasColumnName("email_subject_keyword")
                .IsRequired();
            entity.Property(x => x.Sync)
                .HasColumnName("sync");
            entity.Property(x => x.Description)
                .HasColumnName("description");
            entity.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("now()")
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.Subject)
                .WithMany()
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WorkKeyField>(entity =>
        {
            entity.ToTable("work_key_field");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.WorkId)
                .HasColumnName("work_id");
            entity.Property(x => x.Name)
                .HasColumnName("name")
                .IsRequired();
            entity.Property(x => x.Description)
                .HasColumnName("description");
            entity.Property(x => x.SortOrder)
                .HasColumnName("sort_order");

            entity.HasOne(x => x.Work)
                .WithMany()
                .HasForeignKey(x => x.WorkId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RequiredBlock>(entity =>
        {
            entity.ToTable("required_block");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.WorkId)
                .HasColumnName("work_id");
            entity.Property(x => x.Name)
                .HasColumnName("name")
                .IsRequired();
            entity.Property(x => x.BlockType)
                .HasColumnName("block_type")
                .HasColumnType("block_type_enum");
            entity.Property(x => x.Language)
                .HasColumnName("language");
            entity.Property(x => x.IsRequired)
                .HasColumnName("is_required");
            entity.Property(x => x.IsUnique)
                .HasColumnName("is_unique");
            entity.Property(x => x.Comment)
                .HasColumnName("comment");

            entity.HasOne(x => x.Work)
                .WithMany()
                .HasForeignKey(x => x.WorkId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Response>(entity =>
        {
            entity.ToTable("response");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.WorkId)
                .HasColumnName("work_id");
            entity.Property(x => x.StudentId)
                .HasColumnName("student_id");
            entity.Property(x => x.SenderName)
                .HasColumnName("sender_name");
            entity.Property(x => x.SenderEmail)
                .HasColumnName("sender_email");
            entity.Property(x => x.EmlPath)
                .HasColumnName("eml_path");
            entity.Property(x => x.OriginalEmailRef)
                .HasColumnName("original_email_ref");
            entity.Property(x => x.EmailSubject)
                .HasColumnName("email_subject");
            entity.Property(x => x.NormalizedSubject)
                .HasColumnName("normalized_subject");
            entity.Property(x => x.MatchedKeyword)
                .HasColumnName("matched_keyword");
            entity.Property(x => x.ReceivedAt)
                .HasColumnName("received_at");
            entity.Property(x => x.Remarks)
                .HasColumnName("remarks");
            entity.Property(x => x.AgentRemarks)
                .HasColumnName("agent_remarks");
            entity.Property(x => x.Notes)
                .HasColumnName("notes");
            entity.Property(x => x.ParseStatus)
                .HasColumnName("parse_status")
                .HasColumnType("parse_status_enum");
            entity.Property(x => x.ParseError)
                .HasColumnName("parse_error");
            entity.Property(x => x.FormationError)
                .HasColumnName("formation_error");
            entity.Property(x => x.SendingError)
                .HasColumnName("sending_error");
            entity.Property(x => x.SendStatus)
                .HasColumnName("send_status")
                .HasColumnType("send_status_enum");
            entity.Property(x => x.SentAt)
                .HasColumnName("sent_at");

            entity.HasOne(x => x.Work)
                .WithMany()
                .HasForeignKey(x => x.WorkId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ResponseArtifact>(entity =>
        {
            entity.ToTable("response_artifact");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.ResponseId)
                .HasColumnName("response_id");
            entity.Property(x => x.RequiredBlockId)
                .HasColumnName("required_block_id");
            entity.Property(x => x.Type)
                .HasColumnName("type")
                .HasColumnType("block_type_enum");
            entity.Property(x => x.Source)
                .HasColumnName("source")
                .HasColumnType("artifact_source_enum");
            entity.Property(x => x.TextContent)
                .HasColumnName("text_content");
            entity.Property(x => x.AttachmentName)
                .HasColumnName("attachment_name");
            entity.Property(x => x.ZipName)
                .HasColumnName("zip_name");
            entity.Property(x => x.ZipInnerPath)
                .HasColumnName("zip_inner_path");
            entity.Property(x => x.RepoUrl)
                .HasColumnName("repo_url");
            entity.Property(x => x.RepoFilePath)
                .HasColumnName("repo_file_path");
            entity.Property(x => x.CommitRef)
                .HasColumnName("commit_ref");
            entity.Property(x => x.Language)
                .HasColumnName("language");
            entity.Property(x => x.ParseStatus)
                .HasColumnName("parse_status")
                .HasColumnType("parse_status_enum");
            entity.Property(x => x.ParseError)
                .HasColumnName("parse_error");

            entity.HasOne(x => x.Response)
                .WithMany(r => r.Artifacts)
                .HasForeignKey(x => x.ResponseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.RequiredBlock)
                .WithMany()
                .HasForeignKey(x => x.RequiredBlockId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WorkKeyFieldValue>(entity =>
        {
            entity.ToTable("work_key_field_value");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.WorkId)
                .HasColumnName("work_id");
            entity.Property(x => x.StudentId)
                .HasColumnName("student_id");
            entity.Property(x => x.KeyFieldId)
                .HasColumnName("work_key_field_id");
            entity.Property(x => x.Value)
                .HasColumnName("value")
                .IsRequired();
        });

        modelBuilder.Entity<AttendanceDay>(entity =>
        {
            entity.ToTable("attendance_day");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.SubjectId)
                .HasColumnName("subject_id");
            entity.Property(x => x.Day)
                .HasColumnName("day")
                .HasColumnType("date");
            entity.Property(x => x.PhotoPath)
                .HasColumnName("photo_path");
            entity.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("now()")
                .ValueGeneratedOnAdd();

            entity.HasOne(x => x.Subject)
                .WithMany()
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.SubjectId, x.Day }).IsUnique();
        });

        modelBuilder.Entity<AttendanceRecord>(entity =>
        {
            entity.ToTable("attendance_record");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            entity.Property(x => x.DayId)
                .HasColumnName("day_id");
            entity.Property(x => x.StudentId)
                .HasColumnName("student_id");
            entity.Property(x => x.Present)
                .HasColumnName("present");

            entity.HasOne(x => x.Day)
                .WithMany(d => d.Records)
                .HasForeignKey(x => x.DayId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Student)
                .WithMany()
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.DayId, x.StudentId }).IsUnique();
        });

        modelBuilder.Entity<SyncStatus>(entity =>
        {
            entity.ToTable("sync_status");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();
            entity.Property(x => x.Running)
                .HasColumnName("running");
            entity.Property(x => x.StartedAt)
                .HasColumnName("started_at");
            entity.Property(x => x.FinishedAt)
                .HasColumnName("finished_at");
            entity.Property(x => x.CreatedCount)
                .HasColumnName("created_count");
            entity.Property(x => x.NotCreatedCount)
                .HasColumnName("not_created_count");
            entity.Property(x => x.Error)
                .HasColumnName("error");
        });

        modelBuilder.Entity<AgentFileText>(entity =>
        {
            entity.ToTable("agent_file_text");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ResponseId).HasColumnName("response_id");
            entity.Property(x => x.AttachmentIndex).HasColumnName("attachment_index");
            entity.Property(x => x.FileName).HasColumnName("file_name");
            entity.Property(x => x.ContentType).HasColumnName("content_type");
            entity.Property(x => x.Text).HasColumnName("text").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
        });

        modelBuilder.Entity<AgentAnswer>(entity =>
        {
            entity.ToTable("agent_answer");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.ResponseId).HasColumnName("response_id");
            entity.Property(x => x.Text).HasColumnName("text").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at");
        });
    }
}
