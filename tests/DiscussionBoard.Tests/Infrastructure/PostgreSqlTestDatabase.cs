using Npgsql;
using Testcontainers.PostgreSql;

namespace DiscussionBoard.Tests.Infrastructure
{
    public class PostgreSqlTestDatabase : IAsyncDisposable
    {
        private static readonly Lazy<Task<PostgreSqlContainer>> SharedContainer =
            new(StartContainerAsync);

        private readonly string _databaseName;
        private readonly string _adminConnectionString;

        private PostgreSqlTestDatabase(
            string databaseName,
            string adminConnectionString)
        {
            _databaseName = databaseName;
            _adminConnectionString = adminConnectionString;

            ConnectionString = new NpgsqlConnectionStringBuilder(
                adminConnectionString)
            {
                Database = databaseName
            }.ConnectionString;
        }

        public string ConnectionString { get; }

        private static async Task<PostgreSqlContainer> StartContainerAsync()
        {
            var container = new PostgreSqlBuilder("postgres:17")
                .WithDatabase("postgres")
                .WithUsername("postgres")
                .WithPassword(Guid.NewGuid().ToString("N"))
                .Build();

            try
            {
                await container.StartAsync();
                return container;
            }
            catch
            {
                await container.DisposeAsync();
                throw;
            }
        }

        public static async Task<PostgreSqlTestDatabase> CreateAsync()
        {
            var container = await SharedContainer.Value;
            var adminConnectionString = container.GetConnectionString();
            var databaseName = $"test_{Guid.NewGuid():N}";

            await using var connection =
                new NpgsqlConnection(adminConnectionString);

            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                $"CREATE DATABASE \"{databaseName}\"", connection);

            await command.ExecuteNonQueryAsync();

            return new PostgreSqlTestDatabase(
                databaseName, adminConnectionString);
        }

        public async ValueTask DisposeAsync()
        {
            await using var poolConnection =
                new NpgsqlConnection(ConnectionString);

            NpgsqlConnection.ClearPool(poolConnection);

            await using var connection =
                new NpgsqlConnection(_adminConnectionString);

            await connection.OpenAsync();

            await using var command = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)",
                connection);

            await command.ExecuteNonQueryAsync();
        }

        internal static async Task ShutdownAsync()
        {
            if (SharedContainer.IsValueCreated)
            {
                var container = await SharedContainer.Value;
                await container.DisposeAsync();
            }
        }
    }
}
