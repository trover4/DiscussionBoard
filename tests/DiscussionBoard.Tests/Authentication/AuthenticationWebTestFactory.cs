using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using DiscussionBoard.Data;
using DiscussionBoard.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DiscussionBoard.Tests.Authentication;

internal sealed class AuthenticationWebTestFactory : WebApplicationFactory<DiscussionBoard.Program>
{
    private PostgreSqlTestDatabase? _database;
    private readonly bool _enableTestUser;

    public AuthenticationWebTestFactory(bool enableTestUser = false) =>
        _enableTestUser = enableTestUser;

    public async Task InitializeDatabaseAsync()
    {
        _database = await PostgreSqlTestDatabase.CreateAsync();

        try
        {
            _ = Server;
        }
        catch
        {
            await _database.DisposeAsync();
            _database = null;
            throw;
        }
    }

    public HttpClient Client() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    public HttpClient AuthenticatedClient(string userId)
    {
        var client = Client();
        client.DefaultRequestHeaders.Add(TestUserAuthenticationHandler.UserHeader, userId);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development matches the existing application's no-confirmation test behavior.
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminAccount:Email"] = null,
                ["AdminAccount:Password"] = null
            });
        });

        builder.ConfigureServices(services =>
        {
            if (_enableTestUser)
            {
                services.AddAuthentication()
                    .AddScheme<AuthenticationSchemeOptions, TestUserAuthenticationHandler>(
                        TestUserAuthenticationHandler.Scheme, _ => { });

                services.PostConfigure<AuthenticationOptions>(options =>
                    options.DefaultAuthenticateScheme = TestUserAuthenticationHandler.Scheme);
            }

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
        });
    }

    public override async ValueTask DisposeAsync()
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
                _database = null;
            }
        }
    }
}
