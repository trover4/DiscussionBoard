
using DiscussionBoard.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DiscussionBoard.Tests.Infrastructure
{
    public sealed class ApplicationFixture : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private PostgreSqlTestDatabase? _database;

        public ProjectFixture Project { get; } = new();

        public async ValueTask InitializeAsync()
        {
            _database = await PostgreSqlTestDatabase.CreateAsync();

            try
            {
                _ = Server;
            }
            catch
            {
                await _database.DisposeAsync();
                throw;
            }
        }

        public new async ValueTask DisposeAsync()
        {
            try
            {
                await base.DisposeAsync();
            }
            finally
            {
                if (_database is not null)
                {
                    await _database.DisposeAsync();
                }
            }
        }

        public HttpClient CreateAuthenticatedClient()
        {
            return CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.RemoveAll<ApplicationDbContext>();

                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    if (_database is null)
                    {
                        throw new InvalidOperationException(
                            "The test PostgreSQL database has not been initialized.");
                    }

                    options.UseNpgsql(_database.ConnectionString);
                });

                services
                    .AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                        TestAuthenticationHandler.SchemeName,
                        _ => { });
            });
        }
    }
}
