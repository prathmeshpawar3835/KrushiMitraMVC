using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Controllers;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

public record LedgerPayment(DateTime Date, decimal Amount, string? Note);
public record LedgerBill(VetCase Case, List<VetCaseMedicine> Medicines);
public record VetAccount(Guid VetTenantId, VetProfile? Vet, List<LedgerBill> Bills, List<LedgerPayment> Charges, List<LedgerPayment> Payments, List<VetFollowUp> FollowUps, List<VetInsemination> Inseminations)
{
    /// <summary>What this farmer has reported paying, newest first. Confirmed ones are already inside <see cref="Payments"/>.</summary>
    public List<VetPayment> Reported { get; init; } = new();
    public decimal Billed => Bills.Sum(b => b.Case.Total) + Charges.Sum(c => c.Amount);
    public decimal Paid => Bills.Sum(b => b.Case.Paid) + Payments.Sum(p => p.Amount);
    public decimal Due => Billed - Paid;
}

/// <summary>What registered vets have billed one farmer, read from the vets' own books (never copied, never editable by the farmer).
/// A record belongs to the farmer when (a) the vet billed it from that farmer's visit request, or (b) it carries the farmer's
/// account mobile number, exactly one farmer account has that number, and the vet is approved.
/// Numbers typed into a visit request are not trusted for this.</summary>
public class VetLedger(AppDbContext db)
{
    public const int MaxPhotos = 5;

    /// <summary>Up to five pictures, typed by their content and never by file name. Null when one of them is not acceptable.</summary>
    public static async Task<List<VetVisitPhoto>?> ReadPhotosAsync(Guid owner, IReadOnlyList<IFormFile>? files)
    {
        var chosen = (files ?? Array.Empty<IFormFile>()).Where(f => f.Length > 0).ToList();
        if (chosen.Count > MaxPhotos || chosen.Any(f => f.Length > 4_000_000)) return null;
        var photos = new List<VetVisitPhoto>();
        foreach (var file in chosen)
        {
            using var ms = new MemoryStream(); await file.CopyToAsync(ms); var data = ms.ToArray();
            if (FileSniffer.ImageMime(data) is not { } mime) return null;
            photos.Add(new VetVisitPhoto { VisitId = owner, ContentType = mime, Data = data });
        }
        return photos;
    }

    public static string Last10(string? p) { var d = new string((p ?? "").Where(char.IsDigit).ToArray()); return d.Length >= 10 ? d[^10..] : ""; }

    /// <summary>A database pattern that finds a number however it was typed (spaces, dashes, +91). It may let a few others
    /// through, so whatever it returns is checked again with <see cref="Last10"/>. It keeps whole tables out of memory.</summary>
    public static string PhoneLike(string last10) => "%" + string.Join("%", last10.ToCharArray()) + "%";

    IQueryable<AppUser> FarmerUsers()
    {
        var farms = db.Tenants.IgnoreQueryFilters().Where(t => t.Kind == TenantKind.Farmer && !t.IsDeleted).Select(t => t.Id);
        return db.Users.AsNoTracking().Where(u => !u.IsDeleted && u.PhoneNumber != null && farms.Contains(u.TenantId));
    }

    async Task<List<Guid>> FarmerAccountsAsync(string last10)
    {
        var like = PhoneLike(last10);
        return (await FarmerUsers().Where(u => EF.Functions.Like(u.PhoneNumber!, like)).Select(u => new { u.TenantId, u.PhoneNumber }).ToListAsync())
            .Where(u => Last10(u.PhoneNumber) == last10).Select(u => u.TenantId).ToList();
    }

    /// <summary>Farmer accounts by mobile number; a number shared by two accounts identifies nobody.</summary>
    public async Task<Dictionary<string, Guid>> FarmersByPhoneAsync() =>
        (await FarmerUsers().Select(u => new { u.TenantId, u.PhoneNumber }).ToListAsync()).Select(u => (u.TenantId, Phone: Last10(u.PhoneNumber))).Where(u => u.Phone != "")
            .GroupBy(u => u.Phone).Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => g.First().TenantId);

    /// <summary>The farmer's mobile number if it can identify them, otherwise "".</summary>
    public async Task<string> OwnPhoneAsync(Guid farmer)
    {
        var mine = (await FarmerUsers().Where(u => u.TenantId == farmer).Select(u => u.PhoneNumber).ToListAsync()).Select(Last10).FirstOrDefault(p => p != "") ?? "";
        return mine != "" && (await FarmerAccountsAsync(mine)).Count == 1 ? mine : "";
    }

    /// <summary>The one farmer account with this number, or null.</summary>
    public async Task<Guid?> FarmerWithPhoneAsync(string? phone)
    {
        var wanted = Last10(phone); if (wanted == "") return null;
        var hits = await FarmerAccountsAsync(wanted);
        return hits.Count == 1 ? hits[0] : null;
    }

    IQueryable<T> All<T>() where T : TenantEntity => db.Set<T>().IgnoreQueryFilters().AsNoTracking().Where(x => !x.IsDeleted);

    /// <summary>Is this a doctor who keeps their own books here? Then the farmer may not write bills or payments for them.
    /// Known by an approved doctor's mobile number, or by the name of one who already has an account with this farmer.</summary>
    public async Task<bool> IsRegisteredDoctorAsync(Guid farmer, string? name, string? phone)
    {
        var number = Last10(phone);
        if (number != "")
        {
            var like = PhoneLike(number);
            if ((await All<VetProfile>().Where(v => v.IsVerified && EF.Functions.Like(v.Phone, like)).Select(v => v.Phone).ToListAsync()).Any(p => Last10(p) == number)) return true;
        }
        var wanted = (name ?? "").Trim();
        return wanted != "" && (await ForFarmerAsync(farmer)).Any(a => string.Equals(a.Vet?.Name.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<List<VetAccount>> ForFarmerAsync(Guid farmer)
    {
        var phone = await OwnPhoneAsync(farmer);
        var approved = (await All<VetProfile>().Where(v => v.IsVerified).Select(v => v.TenantId).ToListAsync()).ToHashSet();
        var linked = (await All<VetBillLink>().Where(l => l.TenantId == farmer).Select(l => l.CaseId).ToListAsync()).ToHashSet();
        var links = linked.ToList(); var vetIds = approved.ToList(); var byPhone = phone != ""; var like = PhoneLike(phone);
        var caseIds = (await All<VetCase>().Where(c => links.Contains(c.Id) || (byPhone && vetIds.Contains(c.TenantId) && EF.Functions.Like(c.FarmerPhone!, like)))
                .Select(c => new { c.Id, c.TenantId, c.FarmerPhone }).ToListAsync())
            .Where(c => linked.Contains(c.Id) || (byPhone && Last10(c.FarmerPhone) == phone)).Select(c => c.Id).ToList();
        var cases = await All<VetCase>().Where(c => caseIds.Contains(c.Id)).ToListAsync();
        var medicines = (await All<VetCaseMedicine>().Where(m => caseIds.Contains(m.CaseId)).ToListAsync()).ToLookup(m => m.CaseId);

        bool Mine(Guid vet, string? p) => phone != "" && approved.Contains(vet) && Last10(p) == phone;
        var follow = (await All<VetFollowUp>().Where(f => (f.CaseId != null && caseIds.Contains(f.CaseId.Value)) || (byPhone && vetIds.Contains(f.TenantId) && EF.Functions.Like(f.FarmerPhone!, like))).ToListAsync()).Where(f => (f.CaseId != null && caseIds.Contains(f.CaseId.Value)) || Mine(f.TenantId, f.FarmerPhone)).ToList();
        var ai = (await All<VetInsemination>().Where(a => byPhone && vetIds.Contains(a.TenantId) && EF.Functions.Like(a.FarmerPhone!, like)).ToListAsync()).Where(a => Mine(a.TenantId, a.FarmerPhone)).ToList();

        var reported = await All<VetPayment>().Where(p => p.TenantId == farmer).ToListAsync();

        // money written straight into the vet's udhari vahi (old udhari, or without a bill) on the account with this number
        var opened = new List<Guid>();
        if (byPhone)
        {
            var parties = (await All<KhataParty>().Where(p => p.Kind == PartyKind.Customer && vetIds.Contains(p.TenantId) && EF.Functions.Like(p.Phone!, like)).Select(p => new { p.Id, p.TenantId, p.Phone }).ToListAsync()).Where(p => Last10(p.Phone) == phone).ToList();
            var ids = parties.Select(p => p.Id).ToList();
            var written = (await All<KhataEntry>().Where(e => ids.Contains(e.PartyId)).Select(e => e.PartyId).Distinct().ToListAsync()).ToHashSet();
            opened = parties.Where(p => written.Contains(p.Id)).Select(p => p.TenantId).ToList();
        }

        var vets = opened.Concat(cases.Select(c => c.TenantId)).Concat(follow.Select(f => f.TenantId)).Concat(ai.Select(a => a.TenantId)).Concat(reported.Select(p => p.VetTenantId)).Distinct().ToList();
        var result = new List<VetAccount>();
        foreach (var vet in vets)
        {
            var own = cases.Where(c => c.TenantId == vet).OrderByDescending(c => c.Date).ToList();
            var (charges, payments) = await KhataAsync(vet, phone, own.Select(c => $"vetcase:{c.Id}").ToHashSet());
            var paid = reported.Where(p => p.VetTenantId == vet).OrderByDescending(p => p.Date).ThenByDescending(p => p.CreatedAtUtc).ToList();
            payments.AddRange(paid.Where(p => p.Status == VetPaymentStatus.Received).Select(p => new LedgerPayment(p.Date, p.Amount, p.Note)));
            result.Add(new(vet, await All<VetProfile>().FirstOrDefaultAsync(v => v.TenantId == vet), own.Select(c => new LedgerBill(c, medicines[c.Id].ToList())).ToList(), charges, payments,
                follow.Where(f => f.TenantId == vet).OrderByDescending(f => f.Date).ToList(), ai.Where(a => a.TenantId == vet).OrderByDescending(a => a.Date).ToList()) { Reported = paid });
        }
        return result.OrderByDescending(a => a.Due).ToList();
    }

    /// <summary>Money the vet noted later in their udhari vahi for this farmer. A party with someone else's number is never read,
    /// and one without a number only if every bill on it is this farmer's.</summary>
    async Task<(List<LedgerPayment>, List<LedgerPayment>)> KhataAsync(Guid vet, string phone, HashSet<string> bills)
    {
        // only accounts that can be this farmer's: their number, or one of their bills written on it
        var billKeys = bills.ToList(); var byPhone = phone != ""; var like = PhoneLike(phone);
        var billed = await All<KhataEntry>().Where(e => e.TenantId == vet && billKeys.Contains(e.ClientRequestId!)).Select(e => e.PartyId).Distinct().ToListAsync();
        var parties = await All<KhataParty>().Where(p => p.TenantId == vet && p.Kind == PartyKind.Customer && (billed.Contains(p.Id) || (byPhone && EF.Functions.Like(p.Phone!, like)))).ToListAsync();
        var partyIds = parties.Select(p => p.Id).ToList();
        var entries = (await All<KhataEntry>().Where(e => e.TenantId == vet && partyIds.Contains(e.PartyId)).ToListAsync()).ToLookup(e => e.PartyId);
        var charges = new List<LedgerPayment>(); var payments = new List<LedgerPayment>();
        foreach (var p in parties)
        {
            var number = Last10(p.Phone); var list = entries[p.Id].ToList();
            var fromBills = list.Where(e => e.ClientRequestId?.StartsWith("vetcase:") == true).Select(e => e.ClientRequestId!).ToList();
            var theirs = number != "" ? number == phone : fromBills.Count > 0 && fromBills.All(bills.Contains);
            if (!theirs) continue;
            charges.AddRange(list.Where(e => e.Gave && !bills.Contains(e.ClientRequestId ?? "")).Select(e => new LedgerPayment(e.Date, e.Amount, e.Note)));
            payments.AddRange(list.Where(e => !e.Gave && e.ClientRequestId?.StartsWith("vetpay:") != true).Select(e => new LedgerPayment(e.Date, e.Amount, e.Note)));
        }
        return (charges, payments);
    }
}
