using DiscussionBoard.Data;
using DiscussionBoard.Tests.Infrastructure;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Tests.DatabaseAndUI
{
    public sealed class MigrationExecutionTests
    {
        [Fact(DisplayName = "Migration - applies to a fresh isolated PostgreSQL database")]
        public async Task MigrationsCreateDomainTables()
        {
            // Use a separate database: never migrate or alter the student's development database.
            await using var database = await PostgreSqlTestDatabase.CreateAsync();

            var services = new ServiceCollection();

            services.AddLogging();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(database.ConnectionString));

            services.AddDefaultIdentity<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await context.Database.MigrateAsync(
                cancellationToken: TestContext.Current.CancellationToken);

            await context.Database.OpenConnectionAsync(
                TestContext.Current.CancellationToken);

            var connection = context.Database.GetDbConnection();

            foreach (string entityName in new[] { "Forum", "DiscussionThread", "Post" })
            {
                Type type = ApplicationTypeLocator.RequireByName(entityName);
                string? table = context.Model.FindEntityType(type)?.GetTableName();

                Assert.False(string.IsNullOrWhiteSpace(table),
                    $"The EF Core model must map {entityName}.");

                await using var command = connection.CreateCommand();

                command.CommandText = """
                    SELECT COUNT(*)
                    FROM information_schema.tables
                    WHERE table_schema = 'public'
                        AND table_type = 'BASE TABLE'
                        AND table_name = @name
                    """;

                var parameter = command.CreateParameter();
                parameter.ParameterName = "@name";
                parameter.Value = table;
                command.Parameters.Add(parameter);

                Assert.Equal(1L, Convert.ToInt64(
                    await command.ExecuteScalarAsync(
                        TestContext.Current.CancellationToken)));
            }
        }
    }
}
