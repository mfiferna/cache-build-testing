using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CacheBench.IntegrationTests;

/// <summary>Boots an app in-memory against a throwaway SQLite file.</summary>
/// <typeparam name="TMarker">Any type from the target app's entry assembly.</typeparam>
public class TempDbFactory<TMarker> : WebApplicationFactory<TMarker> where TMarker : class
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"cachebench-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath};Pooling=false");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        File.Delete(_dbPath);
    }
}
