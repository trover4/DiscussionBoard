using Xunit;
using DiscussionBoard.Tests.Infrastructure;

[assembly: AssemblyFixture(typeof(PostgreSqlAssemblyFixture))]

namespace DiscussionBoard.Tests.Infrastructure
{
    public class PostgreSqlAssemblyFixture : IAsyncLifetime
    {
        public ValueTask InitializeAsync()
        {
            return ValueTask.CompletedTask;
        }

        public async ValueTask DisposeAsync()
        {
            await PostgreSqlTestDatabase.ShutdownAsync();
        }
    }
}
