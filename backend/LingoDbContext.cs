using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

public class LingoDbContext(DbContextOptions<LingoDbContext> options) : DbContext(options)
{
    public DbSet<Lesson> Lessons => Set<Lesson>();

    public DbSet<Sentence> Sentences => Set<Sentence>();

    public DbSet<Variant> Variants => Set<Variant>();

    public DbSet<Progress> Progress => Set<Progress>();

    public DbSet<Attempt> Attempts => Set<Attempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Attempt>().Property(attempt => attempt.Id).ValueGeneratedNever();
    }
}
