using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SkillSwap_Second_delieverable.Data
{
    // Applies the Identity migrations and then the idempotent SQL script for the Dapper tables.
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
        {
            if (!configuration.GetValue("Database:AutoInitialize", true)) return;

            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(DatabaseInitializer));

            try
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await context.Database.MigrateAsync();

                using var stream = typeof(DatabaseInitializer).Assembly
                    .GetManifestResourceStream("SkillSwap.Schema.sql")
                    ?? throw new InvalidOperationException("Embedded schema script not found.");
                using var reader = new StreamReader(stream);
                var script = await reader.ReadToEndAsync();

                using var connection = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));

                // "GO" is a tool command rather than SQL, so each batch is sent separately.
                foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(batch))
                        await connection.ExecuteAsync(batch);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Database setup failed. Check DefaultConnection, or run Database/SkillSwap_Schema.sql manually.");
            }
        }
    }
}
