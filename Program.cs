using SkillSwap_Second_delieverable.Middleware;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using SkillSwap_Second_delieverable.Data;
using SkillSwap_Second_delieverable.Hubs;
using SkillSwap_Second_delieverable.Models;
using SkillSwap_Second_delieverable.Models.Interfaces;
using SkillSwap_Second_delieverable.Models.Repository;
using SkillSwap_Second_delieverable.Services;

namespace SkillSwap_Second_delieverable
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllersWithViews();
            builder.Services.AddRazorPages();

            // In-memory cache for the skill catalogue and public student list.
            builder.Services.AddMemoryCache();

            // Existing Skill-specific repository plus reusable generic Dapper repository.
            builder.Services.AddScoped<ISkillRepository, SkillRepository>();
            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            // AddIdentity registers the role services too (AspNetRoles / AspNetUserRoles tables).
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            builder.Services.AddTransient<IEmailSender, SkillSwapEmailSender>();
            builder.Services.AddScoped<IStudentDirectory, StudentDirectory>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<IAvailabilityService, AvailabilityService>();
            builder.Services.AddScoped<IMatchingService, MatchingService>();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ILearningPlanService, LearningPlanService>();
            builder.Services.AddScoped<IRatingService, RatingService>();
            builder.Services.AddScoped<IAdminStatsService, AdminStatsService>();
            builder.Services.AddScoped<IUserDataCleaner, UserDataCleaner>();
            builder.Services.AddScoped<IAdminService, AdminService>();
            builder.Services.AddSingleton<IRequestLog, RequestLog>();

            // Authorization: role-based and claim-based rules are registered as named policies.
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(AppPolicies.AdminOnly, policy => policy.RequireRole(AppRoles.Admin));
                options.AddPolicy(AppPolicies.SuperAdmin, policy => policy
                    .RequireRole(AppRoles.Admin)
                    .RequireClaim(AppClaims.AdminLevel, AppClaims.SuperLevel));
            });

            // Check the security stamp on every request so a locked or demoted account loses access at once.
            builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
            builder.Services.ConfigureApplicationCookie(o =>
            {
                o.AccessDeniedPath = "/Home/AccessDenied";
            });

            builder.Services.Configure<IdentityOptions>(options =>
            {
                // Set Identity:RequireConfirmedEmail=true (and configure Smtp) to force email verification.
                options.SignIn.RequireConfirmedAccount =
                    builder.Configuration.GetValue("Identity:RequireConfirmedEmail", false);
                options.User.RequireUniqueEmail = true;
            });

            // ASP.NET Core Session State (temporary copy of the learning plan).
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // Real-time notifications.
            builder.Services.AddSignalR();

            var app = builder.Build();

            // Creates any missing tables on a new (local or Azure SQL) database.
            await DatabaseInitializer.InitializeAsync(app.Services, app.Configuration);

            // Creates the Admin/Student roles and the first administrator account.
            if (app.Configuration.GetValue("Database:AutoInitialize", true))
                await IdentitySeeder.SeedAsync(app.Services, app.Configuration);

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            // Custom middleware: both run before routing and before any controller action.
            app.UseMiddleware<SecurityHeadersMiddleware>();
            app.UseMiddleware<RequestLoggingMiddleware>();

            app.UseRouting();

            app.UseSession();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.MapRazorPages();

            // Quick check for Azure: shows whether the app can reach its database.
            app.MapGet("/health", async (IConfiguration config) =>
            {
                try
                {
                    using var connection = new Microsoft.Data.SqlClient.SqlConnection(config.GetConnectionString("DefaultConnection"));
                    await connection.OpenAsync();
                    return Results.Ok("Healthy: database connection works.");
                }
                catch (Exception ex)
                {
                    return Results.Json($"Unhealthy: {ex.GetType().Name}", statusCode: 503);
                }
            });
            app.MapHub<NotificationHub>("/notificationHub");
            app.MapHub<CallHub>("/hubs/call");

            await app.RunAsync();
        }
    }
}
