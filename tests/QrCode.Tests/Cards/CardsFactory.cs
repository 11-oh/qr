using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace QrCode.Tests.Cards;

/// <summary>
/// The API with its own throwaway SQLite database and generous rate limits.
/// Pass settings to override either (for example a tiny CreatePerHour).
/// </summary>
public class CardsFactory : WebApplicationFactory<Program>
{
    private readonly string _dbFile = Path.Combine(Path.GetTempPath(), $"cards-test-{Guid.NewGuid():N}.db");
    private readonly Dictionary<string, string?> _settings;
    private string? _environment;

    // xUnit needs exactly one public constructor; use CardsFactory.With(...) for custom settings.
    public CardsFactory() : this([]) { }

    public static CardsFactory With(params (string Key, string Value)[] overrides) => new(overrides);

    private CardsFactory(IEnumerable<(string Key, string Value)> overrides)
    {
        _settings = new()
        {
            ["ConnectionStrings:Cards"] = $"Data Source={_dbFile}",
            ["RateLimits:CreatePerHour"] = "100000",
            ["RateLimits:DeletePerHour"] = "100000",
            ["RateLimits:ReportPerHour"] = "100000",
        };
        foreach (var (k, v) in overrides) _settings[k] = v;
    }

    /// <summary>The API running as a different hosting environment (the tests default to Development).</summary>
    public static CardsFactory InEnvironment(string environment, params (string Key, string Value)[] overrides) =>
        new(overrides) { _environment = environment };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        if (_environment is not null) builder.UseEnvironment(_environment);
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(_settings));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try { File.Delete(_dbFile); } catch (IOException) { }
    }
}
