using System.Net;
using DiscussionBoard.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;
using System.Security.Cryptography;

namespace DiscussionBoard
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            string logPath = Path.Combine(builder.Environment.ContentRootPath, "Logs",  "discussionboard-.json");

            builder.Configuration["Serilog:WriteTo:1:Args:configure:0:path"] = logPath;

            builder.Services.AddSerilog((services, configuration) =>
                configuration.ReadFrom.Configuration(builder.Configuration));

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                                   throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
                    options.SignIn.RequireConfirmedAccount = !builder.Environment.IsDevelopment())
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            builder.Services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Forums");
                options.Conventions.AuthorizeFolder("/Discussions");
                options.Conventions.AuthorizePage("/MyProfile");
            });

            builder.Services.AddSingleton<ILogReader, JsonLogReader>();

            builder.Services.AddScoped<DiscussionThreadService>();

            builder.Services.AddScoped<PostService>();

            builder.Services.AddScoped<ForumService>();

            builder.Services.AddScoped<IUserProfileService, UserProfileService>();

            builder.Services.AddScoped<IApplicationAuthorizationService, ApplicationAuthorizationService>();

            // Use the resource-based policy to authorize edits to threads and individual posts.
            builder.Services.AddAuthorizationBuilder()
                            .AddPolicy(ApplicationAuthorizationPolicies.IsOwnerOrAdmin, policy =>
                {
                    policy.Requirements.Add(new IsOwnerOrAdminRequirement());
                });

            // The handler handles the policy by checking administrator status and author ownership.
            builder.Services.AddSingleton<IAuthorizationHandler, IsOwnerOrAdminHandler>();

            string knownProxy = builder.Configuration.GetValue<string?>("KnownProxy") ?? "172.30.50.10";

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor |
                    ForwardedHeaders.XForwardedProto;
                options.KnownProxies.Add(IPAddress.Parse(knownProxy));
                options.ForwardLimit = 1;
            });

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var db = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    db.Database.Migrate();

                    app.Logger.LogInformation("Database migrations applied.");

                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Database migration failed.");
                    throw;
                }

                try
                {
                    var roles = scope.ServiceProvider
                        .GetRequiredService<RoleManager<IdentityRole>>();
                    if (!roles.RoleExistsAsync(ApplicationRoles.Admin)
                            .GetAwaiter().GetResult())
                    {
                        var result = roles.CreateAsync(
                                new IdentityRole(ApplicationRoles.Admin))
                            .GetAwaiter().GetResult();
                        if (!result.Succeeded)
                        {
                            throw new InvalidOperationException(
                                "Unable to create Admin role");
                        }
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Role initialization failed");
                    throw;
                }

                try
                {
                    var email = app.Configuration["AdminAccount:Email"];
                    var password = app.Configuration["AdminAccount:Password"];
                    if (email is not null || password is not null)
                    {
                        if (string.IsNullOrWhiteSpace(email) ||
                            string.IsNullOrWhiteSpace(password) ||
                            !new System.ComponentModel.DataAnnotations
                                .EmailAddressAttribute().IsValid(email))
                            throw new InvalidOperationException(
                                "Invalid administrator configuration");

                        var users = scope.ServiceProvider
                            .GetRequiredService<UserManager<ApplicationUser>>();
                        var admin = users.FindByEmailAsync(email)
                            .GetAwaiter().GetResult();
                        if (admin is null)
                        {
                            admin = new ApplicationUser
                            {
                                UserName = email,
                                Email = email,
                                EmailConfirmed = true
                            };
                            var created = users.CreateAsync(admin, password)
                                .GetAwaiter().GetResult();
                            if (!created.Succeeded)
                                throw new InvalidOperationException(
                                    "Administrator creation failed");
                            var assigned = users.AddToRoleAsync(admin,
                                ApplicationRoles.Admin).GetAwaiter().GetResult();
                            if (!assigned.Succeeded)
                            {
                                var removed = users.DeleteAsync(admin)
                                    .GetAwaiter().GetResult();
                                if (!removed.Succeeded)
                                    throw new InvalidOperationException(
                                        "Administrator cleanup failed; seek help");
                                throw new InvalidOperationException(
                                    "Administrator role assignment failed");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Administrator seeding failed");
                    throw;
                }

            }

            app.UseForwardedHeaders();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days.
                // You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                // app.UseHsts();
            }

            app.Use(async (HttpContext context, RequestDelegate next) =>
            {
                var nonce = Convert.ToBase64String(
                    RandomNumberGenerator.GetBytes(32));

                context.Items["CspNonce"] = nonce;

                context.Response.Headers.XFrameOptions = "DENY";

                context.Response.Headers.ContentSecurityPolicy =
                    "default-src 'self'; " +
                    $"script-src 'self' 'nonce-{nonce}'; " +
                    "style-src 'self'; " +
                    "img-src 'self' data:; " +
                    "font-src 'self'; " +
                    "connect-src 'self'; " +
                    "object-src 'none'; " +
                    "base-uri 'self'; " +
                    "form-action 'self'; " +
                    "frame-ancestors 'none';";

                await next(context);
            });

            // app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapRazorPages()
                .WithStaticAssets();

            app.Run();
        }
    }
}
