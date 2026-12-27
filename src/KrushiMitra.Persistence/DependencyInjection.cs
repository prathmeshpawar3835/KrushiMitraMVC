using KrushiMitra.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KrushiMitra.Persistence;

public static class DependencyInjection
{
    /// <summary>Provider "SqlServer" (uses the migrations in this project), "Postgres" or "Sqlite" (zero-setup local development and tests).</summary>
    public static IServiceCollection AddPersistence(this IServiceCollection s, IConfiguration cfg)
    {
        var provider = cfg["Database:Provider"] ?? "Sqlite";
        var conn = cfg.GetConnectionString("Default") ?? "Data Source=krushimitra.dev.db";
        s.AddDbContext<AppDbContext>(o =>
        {
            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase)) o.UseSqlServer(conn);
            else if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase)) o.UseNpgsql(conn);
            else o.UseSqlite(conn);
        });
        s.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        return s;
    }
}
