using Testcontainers.PostgreSql;

namespace DiscussionBoard.Tests.Infrastructure
{
    public class PostgreSqlTestDatabase : IAsyncDisposable
    {
        private readonly PostgreSqlContainer _container;

        private PostgreSqlTestDatabase(PostgreSqlContainer container)
        {
            _container = container;
        }

        public string ConnectionString => _container.GetConnectionString();

        public static async Task<PostgreSqlTestDatabase> CreateAsync()
        {
            var container = new PostgreSqlBuilder("postgres:17")
                .WithDatabase("discussionboard-test")
                .WithUsername("postgres")
                .WithPassword(Guid.NewGuid().ToString("N"))
                .Build();

            try
            {
                await container.StartAsync();
                return new PostgreSqlTestDatabase(container);
            }
            catch
            {
                await container.DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _container.DisposeAsync();
        }
    }
}
