using Xunit;
using DiscussionBoard.Tests.Infrastructure;

[assembly: AssemblyFixture(typeof(PostgreSqlAssemblyFixture))]

namespace DiscussionBoard.Tests.Infrastructure
{
    /// <summary>
    /// Manages the assembly level lifetime of the PostgreSQL container.
    /// Intended to allow for a shared test database to be used.
    /// </summary>
    public class PostgreSqlAssemblyFixture : IAsyncLifetime
    {
        /// <summary>
        /// Completes initialization of the fixture without starting the PostgreSQL container.
        /// Container startup begins when a test database is requested.
        /// </summary>
        /// <returns></returns>
        public ValueTask InitializeAsync()
        {
            return ValueTask.CompletedTask;
        }

        /// <summary>
        /// Shuts down the shared PostgreSQL container after all tests have completed.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            await PostgreSqlTestDatabase.ShutdownAsync();
        }
    }
}
