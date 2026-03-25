using DocumentFinder.Models;
using Microsoft.EntityFrameworkCore;

namespace DocumentFinder.Data;

public class DocumentDbContext : DbContext
{
    public DocumentDbContext(DbContextOptions<DocumentDbContext> options) : base(options)
    {
    }

    public DbSet<Document> Documents => Set<Document>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(entity =>
        {
            entity.HasIndex(d => d.Title);
            entity.HasIndex(d => d.Category);

            entity.Property(d => d.Tags).HasMaxLength(500);
        });

        base.OnModelCreating(modelBuilder);
    }
}

