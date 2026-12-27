using System.Security.Cryptography;
using System.Text.Json;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

/// <summary>API keys the administrator typed in the app. They are stored encrypted (AppSetting) and are never sent back to a page.</summary>
public class ApiKeyStore(IServiceScopeFactory scopes, IDataProtectionProvider protection)
{
    public const string Ai = "Secret:Ai", Market = "Secret:Market";
    readonly IDataProtector protector = protection.CreateProtector("KrushiMitra.ApiKeys");

    public AiProviderOptions? AiProvider() => Read(Ai) is { } json ? JsonSerializer.Deserialize<AiProviderOptions>(json) : null;
    public string? MarketKey() => Read(Market);

    string? Read(string key)
    {
        using var scope = scopes.CreateScope();
        var value = scope.ServiceProvider.GetRequiredService<AppDbContext>().AppSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefault();
        if (string.IsNullOrEmpty(value)) return null;
        try { return protector.Unprotect(value); }
        catch (CryptographicException) { return null; } // this server's protection keys changed: the admin enters the key again
    }

    /// <summary>null removes the key.</summary>
    public async Task SaveAsync(string key, string? value)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (row == null) db.AppSettings.Add(row = new AppSetting { Key = key });
        row.Value = value == null ? "" : protector.Protect(value);
        await db.SaveChangesAsync();
    }
}
