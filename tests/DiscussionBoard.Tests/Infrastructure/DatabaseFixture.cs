using DiscussionBoard.Data;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Tests.Infrastructure
{
    /// <summary>
    /// Provides an isolated PostgreSQL database and configured database context for testing.
    /// </summary>
    public sealed class DatabaseFixture : IAsyncDisposable
    {
        private readonly PostgreSqlTestDatabase _database;

        public DbContextOptions<ApplicationDbContext> Options { get; }

        private DatabaseFixture(
            PostgreSqlTestDatabase database,
            DbContextOptions<ApplicationDbContext> options)
        {
            _database = database;
            Options = options;
        }

        /// <summary>
        /// Creates a PostgreSQL test database, configures the database context,
        /// and initializes the database schema.
        /// Removes the database if initialization fails.
        /// </summary>
        /// <returns></returns>
        public static async Task<DatabaseFixture> CreateAsync()
        {
            var database = await PostgreSqlTestDatabase.CreateAsync();

            try
            {
                DbContextOptions<ApplicationDbContext> options =
                    new DbContextOptionsBuilder<ApplicationDbContext>()
                        .UseNpgsql(database.ConnectionString)
                        .Options;

                DatabaseFixture fixture = new(database, options);

                await using ApplicationDbContext context = fixture.CreateContext();
                await context.Database.EnsureCreatedAsync();

                return fixture;
            }
            catch
            {
                await database.DisposeAsync();
                throw;
            }
        }

        public ApplicationDbContext CreateContext()
        {
            return new ApplicationDbContext(Options);
        }

        /// <summary>
        /// Removes the PostgreSQL test database when the fixture is no longer needed.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            await _database.DisposeAsync();
        }
    }
}
