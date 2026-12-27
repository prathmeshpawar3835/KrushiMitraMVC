using System.Text.Json;
using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Services;

public record NavItem(string Url, string Key, string Module, string Icon, string Group)
{
    public static implicit operator NavItem((string Url, string Key, string Module, string Icon, string Group) n) => new(n.Url, n.Key, n.Module, n.Icon, n.Group);
}

/// <summary>The one list of menu entries, used by the side menu, by the admin's per-user menu screen and by the page guard.</summary>
public static class NavMenu
{
    public static readonly NavItem[] All = {
        ("/", "Nav.Dashboard", Modules.Dashboard, "house", ""), ("/VetWork/Quick", "Qb.Title", Modules2.Vets, "receipt-indian-rupee", ""), ("/VetWork/Reminder", "Rem.Title", Modules2.Vets, "bell", ""), ("/VetCalendar", "Cal.Title", Modules2.Vets, "calendar", ""), ("/Finance/Quick", "Qb.Title", Modules.Finance, "receipt-indian-rupee", ""), ("/Farms", "Nav.Farms", Modules.Farms, "wheat", "Nav.GroupFarm"), ("/Crops", "Nav.Crops", Modules.Crops, "sprout", "Nav.GroupFarm"),
        ("/Diary", "Nav.Diary", Modules.Diary, "book-open", "Nav.GroupFarm"), ("/Spray", "Nav.Spray", Modules.Spray, "droplets", "Nav.GroupFarm"), ("/Fertilizer", "Nav.Fertilizer", Modules.Fertilizer, "flask-conical", "Nav.GroupFarm"),
        ("/Irrigation", "Nav.Irrigation", Modules.Irrigation, "shower-head", "Nav.GroupFarm"), ("/Harvest", "Nav.Harvest", Modules.Harvest, "shopping-basket", "Nav.GroupFarm"), ("/m/soil-tests", "Nav.Soil", Modules2.Soil, "test-tube-diagonal", "Nav.GroupFarm"),
        ("/m/water-tests", "Nav.Water", Modules2.Soil, "waves", "Nav.GroupFarm"), ("/m/animals", "Nav.Animals", Modules2.Livestock, "beef", "Nav.GroupFarm"), ("/m/milk", "Nav.Milk", Modules2.Livestock, "milk", "Nav.GroupFarm"),
        ("/m/vet", "Nav.Vet", Modules2.Livestock, "pill", "Nav.GroupFarm"), ("/MyDairy", "Dy.MyMilk", Modules2.Dairy, "milk", ""),
        ("/Dairy/Collect", "Dy.Collect", Modules2.Dairy, "milk", ""), ("/Dairy/Requests", "Dy.Requests", Modules2.Dairy, "inbox", ""), ("/Dairy/Members", "Dy.Members", Modules2.Dairy, "users", ""), ("/Dairy/Payouts", "Dy.Payouts", Modules2.Dairy, "wallet", ""), ("/Dairy/Expenses", "Dy.Expenses", Modules2.Dairy, "indian-rupee", ""), ("/Dairy/Customers", "Dy.Customers", Modules2.Dairy, "store", ""), ("/Dairy/Sales", "Dy.Sales", Modules2.Dairy, "receipt-indian-rupee", ""), ("/Dairy/Stock", "Dy.Stock", Modules2.Dairy, "package", ""), ("/Dairy/Rates", "Dy.Rates", Modules2.Dairy, "indian-rupee", ""), ("/Dairy/Reports", "Dy.Reports", Modules2.Dairy, "chart-pie", ""), ("/Dairy/Messages", "Dy.Messages", Modules2.Dairy, "messages-square", ""), ("/Dairy/Settings", "Dy.Settings", Modules2.Dairy, "id-card", ""), ("/DoctorAccounts", "Vd.Title", Modules2.Vets, "notebook-tabs", ""), ("/Vets", "Nav.Vets", Modules2.Vets, "stethoscope", "Nav.GroupFarm"), ("/VetCare/Receipts", "Vp.Receipts", Modules2.Vets, "wallet", ""), ("/VetWork/Create", "Vw.NewBill", Modules2.Vets, "receipt-indian-rupee", ""), ("/Visits/Inbox", "Vw.Requests", Modules2.Vets, "inbox", ""), ("/VetWork/Cases", "Vw.Bills", Modules2.Vets, "scroll-text", ""), ("/VetWork/Purchases", "Vw.Purchases", Modules2.Vets, "package", ""), ("/VetWork/Medicines", "Vw.Stocks", Modules2.Vets, "pill", ""), ("/VetCare/FollowUps", "Vc.FollowUps", Modules2.Vets, "calendar", ""), ("/VetCare/Inseminations", "Vc.Ai", Modules2.Vets, "dna", ""), ("/VetCare/History", "Vc.History", Modules2.Vets, "book-open", ""), ("/VetCare/Dues", "Vc.Dues", Modules2.Vets, "wallet", ""), ("/VetCare/Report", "Vc.Report", Modules2.Vets, "chart-pie", ""), ("/Vets/Profile", "Vet.Profile", Modules2.Vets, "id-card", ""), ("/Weather", "Nav.Weather", Modules2.Weather, "cloud-sun", "Nav.GroupFarm"),
        ("/Khata", "Nav.Khata", Modules2.Khata, "notebook-tabs", "Nav.GroupMoney"), ("/Finance", "Nav.Finance", Modules.Finance, "indian-rupee", "Nav.GroupMoney"), ("/Labour", "Nav.Labour", Modules.Labour, "users", "Nav.GroupMoney"), ("/Inventory", "Nav.Inventory", Modules.Inventory, "package", "Nav.GroupMoney"),
        ("/Sales", "Nav.Sales", Modules.Sales, "receipt-indian-rupee", "Nav.GroupMoney"), ("/Loans", "Nav.Loans", Modules.Loans, "landmark", "Nav.GroupMoney"), ("/Reports", "Nav.Reports", Modules.Reports, "chart-pie", "Nav.GroupMoney"),
        ("/Market", "Nav.Market", Modules.Sales, "trending-up", "Nav.GroupMarket"), ("/Marketplace", "Nav.Marketplace", Modules2.Marketplace, "handshake", "Nav.GroupMarket"), ("/Shops", "Nav.Shops", Modules2.Shops, "store", "Nav.GroupMarket"),
        ("/Equipment", "Nav.Equipment", Modules2.Equipment, "tractor", "Nav.GroupMarket"), ("/Experts", "Nav.Experts", Modules2.Experts, "graduation-cap", "Nav.GroupMarket"), ("/Community", "Nav.Community", Modules2.Community, "messages-square", "Nav.GroupMarket"),
        ("/Assistant", "Nav.Assistant", Modules2.Assistant, "bot", "Nav.GroupLearn"), ("/m/schemes", "Nav.Schemes", Modules2.Schemes, "landmark", "Nav.GroupLearn"), ("/Documents", "Nav.Documents", Modules2.Documents, "folder-open", "Nav.GroupLearn"),
        ("/Notifications", "Nav.Notifications", Modules2.Notifications, "bell", "Nav.GroupLearn"), ("/Subscription", "Nav.Subscription", Modules.Subscriptions, "credit-card", "Nav.GroupLearn"), ("/m/tickets", "Nav.Support", Modules2.Support, "headset", "Nav.GroupLearn"),
        ("/Help", "Nav.Help", Modules.Dashboard, "circle-help", "Nav.GroupLearn"), ("/Admin", "Nav.Admin", Modules.Admin, "shield-check", "Nav.GroupLearn") };

    /// <summary>The entries a person with these permissions can be given.</summary>
    public static NavItem[] For(Func<string, string, bool> has)
    {
        var isVet = has(Modules2.Vets, "Manage");
        var owner = has(Modules2.Dairy, "Manage"); var isDairy = owner || has(Modules2.Dairy, "Add"); // a dairy sees its books, its staff only collection, a farmer only their own milk
        // a vet manages their own card; farmers browse the directory
        return All.Where(n => has(n.Module, "View") && (n.Url != "/Finance/Quick" || has(n.Module, "Add")))
            .Where(n => n.Url is "/Vets" or "/DoctorAccounts" ? !isVet : isVet || !(n.Url == "/Vets/Profile" || n.Url.StartsWith("/VetWork") || n.Url.StartsWith("/VetCare") || n.Url.StartsWith("/Visits") || n.Url == "/VetCalendar")).Where(n => n.Url == "/MyDairy" ? !isDairy : owner || !n.Url.StartsWith("/Dairy/") || (isDairy && n.Url == "/Dairy/Collect")).ToArray();
    }

    /// <summary>The menu entry a page belongs to: the longest entry its address starts with.</summary>
    public static string? Owner(string path)
    {
        if (path.StartsWith("/Visits/New", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/Visits/Mine", StringComparison.OrdinalIgnoreCase)) return "/Vets";
        return All.Where(n => n.Url != "/" && (path.Equals(n.Url, StringComparison.OrdinalIgnoreCase) || path.StartsWith(n.Url + "/", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(n => n.Url.Length).FirstOrDefault()?.Url;
    }
}

/// <summary>Menus the admin switched off for one user. Kept in AppSettings as "Menu:{userId}"; nothing stored means everything allowed.</summary>
public class MenuStore(AppDbContext db)
{
    static string Key(Guid user) => $"Menu:{user:N}";

    public async Task<HashSet<string>> HiddenAsync(Guid? user)
    {
        if (user == null) return new();
        var key = Key(user.Value);
        var json = await db.AppSettings.AsNoTracking().Where(s => s.Key == key).Select(s => s.Value).FirstOrDefaultAsync();
        if (json == null) return new();
        try { return new(JsonSerializer.Deserialize<string[]>(json) ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase); }
        catch (JsonException) { return new(); }
    }

    public async Task SaveAsync(Guid user, IReadOnlyCollection<string> hidden)
    {
        var key = Key(user);
        // a row saved earlier and then removed is only marked deleted, so it is brought back rather than added twice
        var row = await db.AppSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Key == key);
        if (row == null) db.AppSettings.Add(row = new AppSetting { Key = key });
        row.IsDeleted = false; row.Value = JsonSerializer.Serialize(hidden);
        await db.SaveChangesAsync();
    }
}
