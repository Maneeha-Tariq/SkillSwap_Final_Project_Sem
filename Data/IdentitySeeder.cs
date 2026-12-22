using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using SkillSwap_Second_delieverable.Models;

namespace SkillSwap_Second_delieverable.Data
{
    // Runs at startup: makes sure both roles exist, every user has a role,
    // and (when configured) the first administrator account exists.
    public static class IdentitySeeder
    {
        // First non-empty value (the older "Admin:" keys still work).
        private static string? Pick(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

            try
            {
                var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

                foreach (var role in new[] { AppRoles.Admin, AppRoles.Student })
                    if (!await roles.RoleExistsAsync(role))
                        await roles.CreateAsync(new IdentityRole(role));

                var email = Pick(configuration["AdminSeed:Email"], configuration["Admin:Email"]);
                var password = Pick(configuration["AdminSeed:Password"], configuration["Admin:Password"]);
                var userName = Pick(configuration["AdminSeed:UserName"], configuration["Admin:UserName"]) ?? "admin";

                if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
                {
                    var admin = await users.FindByEmailAsync(email);
                    if (admin == null)
                    {
                        admin = new ApplicationUser { UserName = userName, Email = email, FullName = "SkillSwap Admin", EmailConfirmed = true };
                        var created = await users.CreateAsync(admin, password);
                        if (created.Succeeded)
                            await users.AddClaimAsync(admin, new Claim("FullName", admin.FullName));
                        else
                        {
                            logger.LogError("Admin account was not created: {Errors}",
                                string.Join("; ", created.Errors.Select(e => e.Description)));
                            admin = null;
                        }
                    }

                    if (admin != null)
                    {
                        if (!admin.EmailConfirmed)
                        {
                            admin.EmailConfirmed = true;
                            await users.UpdateAsync(admin);
                        }

                        if (!await users.IsInRoleAsync(admin, AppRoles.Admin))
                            await users.AddToRoleAsync(admin, AppRoles.Admin);

                        var claims = await users.GetClaimsAsync(admin);
                        if (!claims.Any(c => c.Type == AppClaims.AdminLevel && c.Value == AppClaims.SuperLevel))
                            await users.AddClaimAsync(admin, new Claim(AppClaims.AdminLevel, AppClaims.SuperLevel));
                    }
                }

                // Accounts created before roles existed become students.
                foreach (var user in users.Users.ToList())
                    if ((await users.GetRolesAsync(user)).Count == 0)
                        await users.AddToRoleAsync(user, AppRoles.Student);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Role seeding failed. Make sure the database is reachable.");
            }
        }
    }
}
