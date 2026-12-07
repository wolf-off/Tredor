using Microsoft.EntityFrameworkCore;
using SubjectApi.Models;

namespace SubjectApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Subject> Subjects => Set<Subject>();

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
    }
}
