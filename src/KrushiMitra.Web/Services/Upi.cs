using System.Globalization;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace KrushiMitra.Web.Services;

/// <summary>A UPI "pay me" code. The app only draws it: money goes straight from the payer's UPI app to the doctor,
/// and nothing here can tell whether it was paid.</summary>
public record UpiPay(string Id, decimal Amount, string Link, string Image);

public static class Upi
{
    public const string IdPattern = @"^[A-Za-z0-9._\-]{2,256}@[A-Za-z]{2,64}$";

    public static string Key(Guid vet) => $"Upi:{vet}";

    public static async Task<string?> IdAsync(AppDbContext db, Guid vet)
    {
        var key = Key(vet);
        var id = (await db.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key))?.Value;
        return string.IsNullOrEmpty(id) ? null : id;
    }

    /// <summary>Null when there is nothing to pay or the doctor has not given a UPI ID.</summary>
    public static async Task<UpiPay?> ForAsync(AppDbContext db, Guid vet, string? name, decimal amount, string note)
    {
        if (amount <= 0 || await IdAsync(db, vet) is not { } id) return null;
        var link = $"upi://pay?pa={id}&pn={Uri.EscapeDataString(name ?? "")}&am={amount.ToString("0.00", CultureInfo.InvariantCulture)}&cu=INR&tn={Uri.EscapeDataString(note)}";
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(link, QRCodeGenerator.ECCLevel.M, forceUtf8: true);
        return new UpiPay(id, amount, link, "data:image/png;base64," + Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(6)));
    }
}
