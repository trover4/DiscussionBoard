using DiscussionBoard.Data;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Tests.Infrastructure
{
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

        public async ValueTask DisposeAsync()
        {
            await _database.DisposeAsync();
        }
    }
}
