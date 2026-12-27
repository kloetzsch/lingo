using Microsoft.EntityFrameworkCore;

namespace Lingo.Api;

public class LingoDbContext(DbContextOptions<LingoDbContext> options) : DbContext(options)
{
    public DbSet<VocabularyEntry> Vocabulary => Set<VocabularyEntry>();
}
