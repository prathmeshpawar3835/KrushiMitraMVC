using KrushiMitra.Application.Abstractions;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

public record VetSearch(List<VetProfile> Vets, string? Village, string? Taluka, string? District, bool ByVillage);

/// <summary>Approved vets in the signed-in farmer's own taluka (or only their village). Never wider than the taluka.</summary>
public class VetDirectory(AppDbContext db, ICurrentUser me, PlanService plans)
{
    static string Norm(string? s) => (s ?? "").Trim().Normalize().ToUpperInvariant();

    public async Task<VetSearch> NearbyAsync(bool villageOnly = false)
    {
        var u = await db.Users.AsNoTracking().Where(x => x.Id == me.UserId).Select(x => new { x.Village, x.Taluka, x.District }).FirstOrDefaultAsync();
        if (u == null || Norm(u.Taluka).Length == 0 || Norm(u.District).Length == 0) return new(new(), u?.Village, u?.Taluka, u?.District, villageOnly);
        var all = await db.VetProfiles.IgnoreQueryFilters().AsNoTracking().Where(v => !v.IsDeleted && v.IsVerified && v.IsListed).ToListAsync();
        var near = all.Where(v => Norm(v.District) == Norm(u.District) && Norm(v.Taluka) == Norm(u.Taluka) && (!villageOnly || Norm(v.Village) == Norm(u.Village)))
            .OrderByDescending(v => Norm(v.Village) == Norm(u.Village)).ThenBy(v => v.Name).ToList();
        if (plans.Required) { var open = new List<VetProfile>(); foreach (var v in near) if (await plans.HasAccessAsync(v.TenantId)) open.Add(v); near = open; }
        return new(near, u.Village, u.Taluka, u.District, villageOnly);
    }
}
