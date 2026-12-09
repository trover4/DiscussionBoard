using Npgsql;
using Testcontainers.PostgreSql;

namespace DiscussionBoard.Tests.Infrastructure
{
    /// <summary>
    /// Manages a PostgreSQL test database within a Docker container.
    /// </summary>
    public class PostgreSqlTestDatabase : IAsyncDisposable
    {
        private static readonly Lazy<Task<PostgreSqlContainer>> SharedContainer =
            new(StartContainerAsync);

        private readonly string _databaseName;
        private readonly string _adminConnectionString;

        /// <summary>
        /// Initializes the test database and builds the connection string.
        /// </summary>
        /// <param name="databaseName"></param>
        /// <param name="adminConnectionString"></param>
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

        /// <summary>
        /// Creates and starts the container with a randomly generated password.
        /// If startup fails, the container is disposed of before the exception is thrown.
        /// </summary>
        /// <returns></returns>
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

        /// <summary>
        /// Creates a test database within the PostgreSQL container.
        /// Starts the container if it has not been initialized.
        /// </summary>
        /// <returns>An instance of the new teste database</returns>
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

        /// <summary>
        /// Clears the connection pool and removes the test database,
        /// forcibly disconnecting any remaining database connection.
        /// </summary>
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

        /// <summary>
        /// Stops and disposes of the PostgreSQL container if it is initialized.
        /// </summary>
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
