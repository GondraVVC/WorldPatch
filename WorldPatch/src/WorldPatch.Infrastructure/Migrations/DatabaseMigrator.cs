using System.Reflection;
using DbUp;

namespace WorldPatch.Infrastructure.Migrations;

/// <summary>
/// Applies versioned SQL scripts embedded from database/migrations using DbUp.
/// Scripts are embedded resources so migrations run reliably regardless of
/// the deployment working directory (e.g. IIS). Scripts run in filename
/// order; already applied scripts are tracked in a journal table and skipped.
/// </summary>
public static class DatabaseMigrator
{
    public static void Migrate(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
 {
     throw new ArgumentException("Connection string is required.", nameof(connectionString));
        }

        var assembly = typeof(DatabaseMigrator).Assembly;

 var upgradeEngine = DeployChanges.To
     .SqlDatabase(connectionString)
     .WithScriptsEmbeddedInAssembly(assembly, ScriptFilter)
     .LogToConsole()
     .Build();

        var result = upgradeEngine.PerformUpgrade();

        if (!result.Successful)
 {
     throw new InvalidOperationException(
         $"Database migration failed: {result.Error}", result.Error);
 }
    }

    private static bool ScriptFilter(string resourceName)
        => resourceName.Contains("Migrations.Scripts.", StringComparison.Ordinal)
    && resourceName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase);
}
