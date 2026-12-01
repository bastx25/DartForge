using System.Text.Json;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DartForge.EF.DAL;

public class DFDbContextFactory : IDesignTimeDbContextFactory<DFDbContext>
{
    public DFDbContext CreateDbContext(string[] args)
    {
        var environment =
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? "Development";

        var apiBasePath = ResolveApiBasePath();
        var connectionString = ResolveConnectionString(apiBasePath, environment);

        var optionsBuilder = new DbContextOptionsBuilder<DFDbContext>();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            optionsBuilder.UseSqlServer();
        }
        else
        {
            optionsBuilder.UseSqlServer(connectionString);
        }

        return new DFDbContext(optionsBuilder.Options);
    }

    private static string? ResolveConnectionString(string apiBasePath, string environment)
    {
        // 1. Environment variables (highest priority, matching .NET default configuration order)
        var envConn =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings:DefaultConnection");

        if (!string.IsNullOrWhiteSpace(envConn))
        {
            return envConn;
        }

        // 2. User Secrets (if DartForge.Api.csproj defines UserSecretsId and environment is Development)
        if (string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
        {
            var userSecretsConn = TryReadFromUserSecrets(apiBasePath);
            if (!string.IsNullOrWhiteSpace(userSecretsConn))
            {
                return userSecretsConn;
            }
        }

        // 3. appsettings.{Environment}.json
        var envAppSettingsPath = Path.Combine(apiBasePath, $"appsettings.{environment}.json");
        var envFileConn = TryReadConnectionStringFromJson(envAppSettingsPath);
        if (!string.IsNullOrWhiteSpace(envFileConn))
        {
            return envFileConn;
        }

        // 4. appsettings.json
        var appSettingsPath = Path.Combine(apiBasePath, "appsettings.json");
        return TryReadConnectionStringFromJson(appSettingsPath);
    }

    private static string? TryReadFromUserSecrets(string apiBasePath)
    {
        var csprojPath = Path.Combine(apiBasePath, "DartForge.Api.csproj");
        if (!File.Exists(csprojPath))
        {
            return null;
        }

        try
        {
            var doc = XDocument.Load(csprojPath);
            var secretsId = doc.Descendants("UserSecretsId").FirstOrDefault()?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(secretsId))
            {
                return null;
            }

            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData))
            {
                return null;
            }

            var secretsPath = Path.Combine(appData, "Microsoft", "UserSecrets", secretsId, "secrets.json");
            return TryReadConnectionStringFromJson(secretsPath);
        }
        catch
        {
            return null;
        }
    }

    private static string? TryReadConnectionStringFromJson(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(filePath);
            using var json = JsonDocument.Parse(stream);

            if (json.RootElement.TryGetProperty("ConnectionStrings", out var connStrings) &&
                connStrings.ValueKind == JsonValueKind.Object &&
                connStrings.TryGetProperty("DefaultConnection", out var defaultConn) &&
                defaultConn.ValueKind == JsonValueKind.String)
            {
                return defaultConn.GetString();
            }

            if (json.RootElement.TryGetProperty("ConnectionStrings:DefaultConnection", out var flatConn) &&
                flatConn.ValueKind == JsonValueKind.String)
            {
                return flatConn.GetString();
            }
        }
        catch
        {
            // Ignore malformed or inaccessible optional config files at design-time.
        }

        return null;
    }

    private static string ResolveApiBasePath()
    {
        var currentDir = Directory.GetCurrentDirectory();

        var candidates = new[]
        {
            Path.Combine(currentDir, "DartForge.Api"),
            Path.GetFullPath(Path.Combine(currentDir, "..", "DartForge.Api")),
            currentDir
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "appsettings.json")) ||
                File.Exists(Path.Combine(candidate, "DartForge.Api.csproj")))
            {
                return candidate;
            }
        }

        return currentDir;
    }
}
