namespace KrushiMitra.Domain.Common;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Farmer = "Farmer";
    public const string FarmManager = "FarmManager";
    public const string FarmWorker = "FarmWorker";
    public const string FamilyMember = "FamilyMember";
    public const string ShopOwner = "ShopOwner";
    public const string Expert = "Expert";
    public const string Trader = "Trader";
    public const string EquipmentProvider = "EquipmentProvider";
    public const string Support = "Support";
    public const string Veterinarian = "Veterinarian";
    public const string DairyOwner = "DairyOwner";
    public const string DairyStaff = "DairyStaff";
    public static readonly string[] All = { SuperAdmin, Farmer, FarmManager, FarmWorker, FamilyMember, ShopOwner, Expert, Trader, EquipmentProvider, Support, Veterinarian, DairyOwner, DairyStaff };
}

public static class PermissionActions
{
    public static readonly string[] All = { "View", "Add", "Edit", "Delete", "Approve", "Reject", "Print", "Export", "Import", "Download", "Manage", "Assign" };
}

public static class Modules
{
    public const string Dashboard = "Dashboard", Farms = "Farms", Plots = "Plots", Crops = "Crops", Diary = "Diary", Spray = "Spray",
        Fertilizer = "Fertilizer", Irrigation = "Irrigation", Finance = "Finance", Labour = "Labour", Inventory = "Inventory",
        Harvest = "Harvest", Sales = "Sales", Loans = "Loans", Reports = "Reports", Admin = "Admin", Roles = "Roles", Subscriptions = "Subscriptions";
    public static readonly string[] All = new[] { Dashboard, Farms, Plots, Crops, Diary, Spray, Fertilizer, Irrigation, Finance, Labour, Inventory, Harvest, Sales, Loans, Reports, Admin, Roles, Subscriptions }.Concat(Modules2.All).ToArray();
}

public static class Modules2
{
    public const string Soil = "Soil", Schemes = "Schemes", Marketplace = "Marketplace", Shops = "Shops", Equipment = "Equipment", Experts = "Experts",
        Community = "Community", Livestock = "Livestock", Documents = "Documents", Support = "Support", Assistant = "Assistant", Weather = "Weather", Notifications = "Notifications", Khata = "Khata", Vets = "Vets", Dairy = "Dairy";
    public static readonly string[] All = { Soil, Schemes, Marketplace, Shops, Equipment, Experts, Community, Livestock, Documents, Support, Assistant, Weather, Notifications, Khata, Vets, Dairy };
}
