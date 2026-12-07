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
            entity.Property(x => x.Code)
                .HasColumnName("code");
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
                .HasColumnName("full_name")
                .IsRequired();
            entity.Property(x => x.Email)
                .HasColumnName("email")
                .IsRequired();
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
    }
}
