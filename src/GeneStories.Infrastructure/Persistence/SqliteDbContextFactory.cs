using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.Infrastructure.Persistence;

internal static class SqliteDbContextFactory
{
    public static GenealogyDbContext Create(string path)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true,
            // Keep the archive file unlocked between operations so it can be
            // moved, renamed or deleted as soon as the archive is closed.
            Pooling = false,
        }.ToString();

        var options = new DbContextOptionsBuilder<GenealogyDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new GenealogyDbContext(options);
    }
}
