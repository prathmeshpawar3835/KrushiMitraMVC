using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace KrushiMitra.Web.Services;

/// <summary>Tells a farmer about every change a registered doctor makes to their account, with what is billed, paid and left.</summary>
public class VetAccountNotifier(AppDbContext db, ICurrentUser me, VetLedger ledger, VisitNotifier notify, IStringLocalizer<SharedResource> L)
{
    /// <summary>The farmer behind one of the signed-in doctor's customer accounts: by mobile number, else by the bills written on it.</summary>
    public async Task<Guid?> FarmerOfAsync(Guid partyId)
    {
        if (!await db.VetProfiles.AnyAsync()) return null; // only a doctor's books are shared with anyone
        var party = await db.KhataParties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == partyId && p.Kind == PartyKind.Customer); if (party == null) return null;
        if (await ledger.FarmerWithPhoneAsync(party.Phone) is { } byPhone) return byPhone;
        if (VetLedger.Last10(party.Phone) != "") return null; // someone else's number: nothing on it is shown to a farmer
        var cases = (await db.KhataEntries.AsNoTracking().Where(e => e.PartyId == partyId).Select(e => e.ClientRequestId).ToListAsync())
            .Where(r => r?.StartsWith("vetcase:") == true && Guid.TryParse(r[8..], out _)).Select(r => Guid.Parse(r![8..])).ToList();
        var farmers = await db.VetBillLinks.IgnoreQueryFilters().Where(l => !l.IsDeleted && l.VetTenantId == me.TenantId && cases.Contains(l.CaseId)).Select(l => l.TenantId).Distinct().ToListAsync();
        return farmers.Count == 1 ? farmers[0] : null;
    }

    public async Task TellAsync(Guid farmer, string key, string titleKey, string what)
    {
        var vet = await db.VetProfiles.AsNoTracking().Select(v => v.Name).FirstOrDefaultAsync();
        var account = (await ledger.ForFarmerAsync(farmer)).FirstOrDefault(a => a.VetTenantId == me.TenantId);
        var totals = account == null ? "" : $" · {L["Vw.Total"]} ₹{account.Billed:N0} · {L["Vd.Paid"]} ₹{account.Paid:N0} · {L["Vw.Balance"]} ₹{account.Due:N0}";
        await notify.NotifyAsync(farmer, key, titleKey, $"{vet} · {what}{totals}");
    }

    /// <summary>Does nothing when the account belongs to nobody who uses the app, or the doctor is not yet approved.</summary>
    public async Task PartyChangedAsync(Guid partyId, string titleKey, decimal amount)
    {
        if (await FarmerOfAsync(partyId) is not { } farmer) return;
        if ((await ledger.ForFarmerAsync(farmer)).All(a => a.VetTenantId != me.TenantId)) return;
        await TellAsync(farmer, $"act:vacct:{Guid.NewGuid():N}", titleKey, $"₹{amount:N0}");
    }
}
