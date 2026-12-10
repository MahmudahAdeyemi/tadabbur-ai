using Npgsql;

namespace Infrastructure.Persistence;

public static class ConnectionStrings
{
    public const string DatabaseName = "Database";

    /// <summary>
    /// Accepts either the .NET format (Host=...;Database=...) or the URL format that
    /// Neon and other hosts show (postgresql://user:pass@host/db?sslmode=require),
    /// and returns the .NET format Npgsql expects.
    /// </summary>
    public static string Normalise(string value)
    {
        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        var uri = new Uri(value);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = uri.AbsolutePath.Trim('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
        };

        // Carry over ?sslmode=require etc.
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        var sslMode = query["sslmode"];
        if (!string.IsNullOrEmpty(sslMode) && Enum.TryParse<SslMode>(sslMode, ignoreCase: true, out var mode))
            builder.SslMode = mode;

        return builder.ConnectionString;
    }
}
