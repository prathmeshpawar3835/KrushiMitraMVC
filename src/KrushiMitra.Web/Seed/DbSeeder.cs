using KrushiMitra.Domain.Common;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KrushiMitra.Web.Seed;

public static class DbSeeder
{
    static readonly string[] Basic = { "View", "Add", "Edit", "Print", "Export", "Download" };
    public static readonly string[] BusinessRoles = { Roles.ShopOwner, Roles.Trader, Roles.Expert, Roles.EquipmentProvider };
    static readonly string[] Farm = { Modules.Dashboard, Modules.Farms, Modules.Plots, Modules.Crops, Modules.Diary, Modules.Spray, Modules.Fertilizer, Modules.Irrigation, Modules.Finance, Modules.Labour, Modules.Inventory, Modules.Harvest, Modules.Sales, Modules.Loans, Modules.Reports };

    public static string[] ActionsFor(string role, string module)
    {
        var all = PermissionActions.All;
        string[] none = Array.Empty<string>(), view = { "View" };
        bool In(params string[] m) => m.Contains(module);
        // business accounts are their own owners, so they may view and buy their subscription
        if (module == Modules.Subscriptions && (BusinessRoles.Contains(role) || role == Roles.Veterinarian || role == Roles.DairyOwner)) return new[] { "View", "Manage" };
        // a dairy keeps its books; a farmer only reads their own milk
        if (module == Modules2.Dairy) return role switch { Roles.Farmer or Roles.FarmManager or Roles.FamilyMember => view, Roles.DairyOwner => all, Roles.DairyStaff => new[] { "View", "Add" }, _ => none };
        if (module == Modules2.Vets) return role switch { Roles.Farmer or Roles.FarmManager or Roles.FamilyMember => view, Roles.Veterinarian => new[] { "View", "Manage" }, _ => none };
        var social = In(Modules2.Khata, Modules2.Community, Modules2.Support, Modules2.Notifications, Modules2.Documents, Modules2.Assistant);
        switch (role)
        {
            case Roles.Farmer: return In(Modules.Admin, Modules.Roles) ? none : In(Modules2.Shops, Modules2.Equipment, Modules2.Experts) ? new[] { "View", "Add", "Edit" } : all; // platform modules are Super Admin only
            case Roles.FarmManager: return Farm.Contains(module) || social || In(Modules2.Soil, Modules2.Weather, Modules2.Livestock, Modules2.Schemes) ? Basic.Append("Delete").ToArray() : In(Modules2.Marketplace, Modules2.Shops, Modules2.Equipment, Modules2.Experts) ? view : none;
            case Roles.FarmWorker: return In(Modules.Diary, Modules.Spray, Modules.Fertilizer, Modules.Irrigation, Modules.Harvest, Modules.Dashboard) ? new[] { "View", "Add" } : In(Modules2.Notifications) ? view : none;
            case Roles.FamilyMember: return In(Modules.Admin, Modules.Roles, Modules.Subscriptions) ? none : view;
            case Roles.Support: return In(Modules.Admin) ? view : In(Modules2.Support) ? all : none;
            case Roles.ShopOwner: return In(Modules.Dashboard, Modules2.Marketplace) ? view : In(Modules2.Shops) || social ? all : none;
            case Roles.Trader: return In(Modules.Dashboard, Modules2.Shops, Modules2.Equipment) ? view : In(Modules2.Marketplace) || social ? all : none;
            case Roles.Expert: return In(Modules.Dashboard, Modules2.Marketplace) ? view : In(Modules2.Experts) || social ? all : none;
            case Roles.EquipmentProvider: return In(Modules.Dashboard) ? view : In(Modules2.Equipment) || social ? all : none;
            case Roles.Veterinarian: case Roles.DairyOwner: return In(Modules.Dashboard) ? view : social ? all : none;
            case Roles.DairyStaff: return In(Modules.Dashboard, Modules2.Notifications) ? view : none;
            default: return none;
        }
    }

    public static async Task SeedAsync(IServiceProvider sp, bool development)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        if (db.Database.IsSqlServer()) await db.Database.MigrateAsync(); // creates the database if needed and applies pending migrations
        else
        {
            await db.Database.EnsureCreatedAsync(); // SQLite (and, until it has its own migrations, Postgres)
            await AddMissingTablesAsync(db, "Khata");
            await AddMissingTablesAsync(db, "PushSubscriptions");
            await AddMissingTablesAsync(db, "Vet");
            await AddMissingTablesAsync(db, "Dairy");
            await AddMissingTablesAsync(db, "ShopBills");
            await AddMissingTablesAsync(db, "ShopStocks");
            await AddMissingTablesAsync(db, "TradeMessages");
        }
        var roleMgr = sp.GetRequiredService<RoleManager<AppRole>>();

        var names = new Dictionary<string, (string mr, string hi, string en)> {
            [Roles.SuperAdmin] = ("सुपर ॲडमिन", "सुपर एडमिन", "Super Admin"), [Roles.Farmer] = ("शेतकरी / मालक", "किसान / मालिक", "Farmer / Owner"),
            [Roles.FarmManager] = ("शेत व्यवस्थापक", "फार्म मैनेजर", "Farm Manager"), [Roles.FarmWorker] = ("मजूर", "मजदूर", "Farm Worker"),
            [Roles.FamilyMember] = ("कुटुंब सदस्य", "परिवार सदस्य", "Family Member"), [Roles.ShopOwner] = ("कृषी दुकानदार", "कृषि दुकानदार", "Agri Shop Owner"),
            [Roles.Expert] = ("कृषी तज्ञ", "कृषि विशेषज्ञ", "Agriculture Expert"), [Roles.Trader] = ("व्यापारी", "व्यापारी", "Trader / Buyer"),
            [Roles.EquipmentProvider] = ("यंत्र सेवा पुरवठादार", "उपकरण सेवा प्रदाता", "Equipment Provider"), [Roles.Support] = ("सपोर्ट", "सपोर्ट", "Support Admin"), [Roles.Veterinarian] = ("पशुवैद्य", "पशु चिकित्सक", "Veterinarian"),
            [Roles.DairyOwner] = ("दूध डेअरी चालक", "दूध डेयरी संचालक", "Dairy Owner"), [Roles.DairyStaff] = ("डेअरी कामगार", "डेयरी कर्मचारी", "Dairy Staff") };
        var v2 = await db.AppSettings.AnyAsync(s => s.Key == "SeedV2");
        foreach (var r in Roles.All)
        {
            var role = await roleMgr.FindByNameAsync(r);
            if (role == null) { role = new AppRole { Name = r, IsSystem = true, DisplayMr = names[r].mr, DisplayHi = names[r].hi, DisplayEn = names[r].en }; await roleMgr.CreateAsync(role); }
            if (r == Roles.SuperAdmin) continue; // SuperAdmin bypasses checks
            var have = (await db.RolePermissions.Where(p => p.RoleId == role.Id).Select(p => p.Module).Distinct().ToListAsync()).ToHashSet();
            // fresh role: all modules. Existing role: one-time top-up of modules introduced later, never overriding an admin's edits to old modules.
            foreach (var m in Modules.All.Where(m => have.Count == 0 || (!v2 && Modules2.All.Contains(m) && !have.Contains(m))))
                foreach (var a in ActionsFor(r, m)) db.RolePermissions.Add(new RolePermission { RoleId = role.Id, Module = m, Action = a });
        }
        if (!v2) db.AppSettings.Add(new AppSetting { Key = "SeedV2", Value = "1" });
        if (!await db.AppSettings.AnyAsync(s => s.Key == "SeedV3")) // one-time grant for databases seeded before business roles could manage subscriptions
        {
            foreach (var name in BusinessRoles)
                if (await roleMgr.FindByNameAsync(name) is { } br && !db.RolePermissions.Local.Any(p => p.RoleId == br.Id && p.Module == Modules.Subscriptions) && !await db.RolePermissions.AnyAsync(p => p.RoleId == br.Id && p.Module == Modules.Subscriptions))
                    foreach (var a in ActionsFor(name, Modules.Subscriptions)) db.RolePermissions.Add(new RolePermission { RoleId = br.Id, Module = Modules.Subscriptions, Action = a });
            db.AppSettings.Add(new AppSetting { Key = "SeedV3", Value = "1" });
        }
        if (!await db.AppSettings.AnyAsync(s => s.Key == "SeedV4")) // grant the udhari vahi module once to databases seeded before it existed
        {
            foreach (var name in Roles.All.Where(n => n != Roles.SuperAdmin))
                if (await roleMgr.FindByNameAsync(name) is { } kr && !db.RolePermissions.Local.Any(p => p.RoleId == kr.Id && p.Module == Modules2.Khata) && !await db.RolePermissions.AnyAsync(p => p.RoleId == kr.Id && p.Module == Modules2.Khata))
                    foreach (var a in ActionsFor(name, Modules2.Khata)) db.RolePermissions.Add(new RolePermission { RoleId = kr.Id, Module = Modules2.Khata, Action = a });
            db.AppSettings.Add(new AppSetting { Key = "SeedV4", Value = "1" });
        }
        if (!await db.AppSettings.AnyAsync(s => s.Key == "SeedV5")) // grant the vet directory once to databases seeded before it existed
        {
            foreach (var name in Roles.All.Where(n => n != Roles.SuperAdmin))
                if (await roleMgr.FindByNameAsync(name) is { } vr && !db.RolePermissions.Local.Any(p => p.RoleId == vr.Id && p.Module == Modules2.Vets) && !await db.RolePermissions.AnyAsync(p => p.RoleId == vr.Id && p.Module == Modules2.Vets))
                    foreach (var a in ActionsFor(name, Modules2.Vets)) db.RolePermissions.Add(new RolePermission { RoleId = vr.Id, Module = Modules2.Vets, Action = a });
            db.AppSettings.Add(new AppSetting { Key = "SeedV5", Value = "1" });
        }
        if (!await db.AppSettings.AnyAsync(s => s.Key == "SeedV7")) // once: the dairy screens and the dairy plan
        {
            foreach (var name in Roles.All.Where(n => n != Roles.SuperAdmin))
                if (await roleMgr.FindByNameAsync(name) is { } dr && !db.RolePermissions.Local.Any(p => p.RoleId == dr.Id && p.Module == Modules2.Dairy) && !await db.RolePermissions.AnyAsync(p => p.RoleId == dr.Id && p.Module == Modules2.Dairy))
                    foreach (var a in ActionsFor(name, Modules2.Dairy)) db.RolePermissions.Add(new RolePermission { RoleId = dr.Id, Module = Modules2.Dairy, Action = a });
            if (!await db.SubscriptionPlans.AnyAsync(p => p.Audience == TenantKind.Dairy || p.Code == "DAIRY"))
                db.SubscriptionPlans.Add(new SubscriptionPlan { Code = "DAIRY", Name = "Dairy", Audience = TenantKind.Dairy, PriceInr = 499, MaxFarms = 0, MaxPlots = 0, MaxUsers = 2, AiRequestsPerMonth = 200, StorageMb = 1024, VoiceEntry = true, AdvancedReports = true });
            db.AppSettings.Add(new AppSetting { Key = "SeedV7", Value = "1" });
        }
        if (await roleMgr.FindByNameAsync(Roles.DairyStaff) is { } staffRole && !await db.RolePermissions.AnyAsync(p => p.RoleId == staffRole.Id && p.Module == Modules2.Dairy) && !db.RolePermissions.Local.Any(p => p.RoleId == staffRole.Id && p.Module == Modules2.Dairy))
            foreach (var a in ActionsFor(Roles.DairyStaff, Modules2.Dairy)) db.RolePermissions.Add(new RolePermission { RoleId = staffRole.Id, Module = Modules2.Dairy, Action = a });
        // one-time cleanup for databases seeded before Roles/Admin were removed from the Farmer defaults
        var farmerRole = await roleMgr.FindByNameAsync(Roles.Farmer);
        if (farmerRole != null) foreach (var p in await db.RolePermissions.Where(p => p.RoleId == farmerRole.Id && (p.Module == Modules.Admin || p.Module == Modules.Roles)).ToListAsync()) db.RolePermissions.Remove(p);

        if (!await db.SubscriptionPlans.AnyAsync())
        {
            db.SubscriptionPlans.AddRange(
                new SubscriptionPlan { Code = "FREE", Name = "Free", PriceInr = 0, BillingDays = 36500, MaxFarms = 1, MaxPlots = 1, MaxUsers = 1, AiRequestsPerMonth = 10, StorageMb = 100 },
                new SubscriptionPlan { Code = "PREMIUM", Name = "Premium", PriceInr = 499, MaxFarms = 5, MaxPlots = 25, MaxUsers = 2, AiRequestsPerMonth = 200, StorageMb = 1024, VoiceEntry = true, Weather = true, MarketPrices = true, AdvancedReports = true },
                new SubscriptionPlan { Code = "PRO", Name = "Professional", PriceInr = 999, MaxFarms = 25, MaxPlots = 200, MaxUsers = 10, AiRequestsPerMonth = 1000, StorageMb = 5120, VoiceEntry = true, Weather = true, MarketPrices = true, AdvancedReports = true, Livestock = true },
                new SubscriptionPlan { Code = "SHOP", Name = "Shop", Audience = TenantKind.Shop, PriceInr = 1499, MaxFarms = 0, MaxPlots = 0, MaxUsers = 3, AiRequestsPerMonth = 50, StorageMb = 1024 },
                new SubscriptionPlan { Code = "TRADER", Name = "Trader", Audience = TenantKind.Trader, PriceInr = 999, MaxFarms = 0, MaxPlots = 0, MaxUsers = 2, AiRequestsPerMonth = 50, StorageMb = 512 },
                new SubscriptionPlan { Code = "EXPERT", Name = "Expert", Audience = TenantKind.Expert, PriceInr = 499, MaxFarms = 0, MaxPlots = 0, MaxUsers = 1, AiRequestsPerMonth = 100, StorageMb = 512 },
                new SubscriptionPlan { Code = "EQUIP", Name = "Equipment provider", Audience = TenantKind.EquipmentProvider, PriceInr = 499, MaxFarms = 0, MaxPlots = 0, MaxUsers = 2, AiRequestsPerMonth = 20, StorageMb = 512 });
        }
        await db.SaveChangesAsync();
        if (!await db.AppSettings.AnyAsync(s => s.Key == "SeedV6")) // once: the whole app is sold by subscription
        {
            if (!await db.SubscriptionPlans.AnyAsync(p => p.Audience == TenantKind.Vet))
                db.SubscriptionPlans.Add(new SubscriptionPlan { Code = "VET", Name = "Veterinary doctor", Audience = TenantKind.Vet, PriceInr = 499, MaxFarms = 0, MaxPlots = 0, MaxUsers = 1, AiRequestsPerMonth = 200, StorageMb = 1024, VoiceEntry = true });
            foreach (var p in (await db.SubscriptionPlans.Where(p => p.Audience == TenantKind.Farmer).ToListAsync()).Where(p => p.PriceInr > 0))
                p.VoiceEntry = p.Weather = p.MarketPrices = p.AdvancedReports = p.Livestock = true;
            if (await roleMgr.FindByNameAsync(Roles.Veterinarian) is { } vetRole && !await db.RolePermissions.AnyAsync(p => p.RoleId == vetRole.Id && p.Module == Modules.Subscriptions))
                foreach (var a in ActionsFor(Roles.Veterinarian, Modules.Subscriptions)) db.RolePermissions.Add(new RolePermission { RoleId = vetRole.Id, Module = Modules.Subscriptions, Action = a });
            db.AppSettings.Add(new AppSetting { Key = "SeedV6", Value = "1" });
            await db.SaveChangesAsync();
        }
        if (!await db.CropMasters.AnyAsync())
        {
            (string mr, string hi, string en, string cat)[] crops = {
                ("डाळिंब","अनार","Pomegranate","Fruit"),("द्राक्ष","अंगूर","Grapes","Fruit"),("ऊस","गन्ना","Sugarcane","Cash"),("कांदा","प्याज","Onion","Vegetable"),
                ("टोमॅटो","टमाटर","Tomato","Vegetable"),("कापूस","कपास","Cotton","Cash"),("सोयाबीन","सोयाबीन","Soybean","Oilseed"),("गहू","गेहूं","Wheat","Cereal"),
                ("भात","चावल","Rice","Cereal"),("मका","मक्का","Maize","Cereal"),("केळी","केला","Banana","Fruit"),("आंबा","आम","Mango","Fruit"),("पेरू","अमरूद","Guava","Fruit"),
                ("मिरची","मिर्च","Chilli","Vegetable"),("हळद","हल्दी","Turmeric","Spice"),("भाजीपाला","सब्जियां","Vegetables","Vegetable"),("कडधान्य","दलहन","Pulses","Pulse") };
            db.CropMasters.AddRange(crops.Select(c => new CropMaster { NameMr = c.mr, NameHi = c.hi, NameEn = c.en, Category = c.cat }));
        }
        await db.SaveChangesAsync();
        if (development) await SeedDemoAsync(sp, db);
    }

    /// <summary>EnsureCreated does nothing on an existing database, so create just the new tables (and their indexes) if absent. Never alters or drops anything.</summary>
    public static async Task AddMissingTablesAsync(AppDbContext db, string tablePrefix)
    {
        foreach (var raw in db.Database.GenerateCreateScript().Split(";", StringSplitOptions.RemoveEmptyEntries))
        {
            var sql = raw.Trim(); if (sql.StartsWith("GO")) sql = sql[2..].Trim();
            var isTable = sql.StartsWith($"CREATE TABLE \"{tablePrefix}"); var isIndex = (sql.StartsWith("CREATE INDEX") || sql.StartsWith("CREATE UNIQUE INDEX")) && sql.Contains($" ON \"{tablePrefix}");
            if (!isTable && !isIndex) continue;
            sql = sql.Replace("CREATE TABLE ", "CREATE TABLE IF NOT EXISTS ").Replace("CREATE INDEX ", "CREATE INDEX IF NOT EXISTS ").Replace("CREATE UNIQUE INDEX ", "CREATE UNIQUE INDEX IF NOT EXISTS ");
            await db.Database.ExecuteSqlRawAsync(sql.Replace("{", "{{").Replace("}", "}}"));
        }
    }

    /// <summary>Development only: one clearly fake vet near the demo farmer, so the directory can be tried.</summary>
    static async Task EnsureDemoVetAsync(UserManager<AppUser> users, AppDbContext db, string? password)
    {
        const string email = "vet@demo.krushimitra.local";
        if (await users.FindByEmailAsync(email) != null) return;
        var farmer = await users.FindByEmailAsync("farmer@demo.krushimitra.local");
        if (farmer != null && string.IsNullOrWhiteSpace(farmer.Taluka)) { farmer.Village ??= "Sangola"; farmer.Taluka = "Sangola"; farmer.District ??= "Solapur"; await users.UpdateAsync(farmer); }
        var tenant = new Tenant { Name = "DEMO पशु दवाखाना", Kind = TenantKind.Vet }; db.Tenants.Add(tenant); await db.SaveChangesAsync();
        var u = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "डॉ. डेमो पशुवैद्य", PhoneNumber = "9000000007", TenantId = tenant.Id, Village = "Sangola", Taluka = "Sangola", District = "Solapur", PrivacyConsent = true, ConsentAtUtc = DateTime.UtcNow };
        u.PasswordHash = users.PasswordHasher.HashPassword(u, password ?? $"Demo#{Guid.NewGuid():N}aA1!"); // demo only
        var res = await users.CreateAsync(u); if (!res.Succeeded) throw new Exception(string.Join(";", res.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(u, Roles.Veterinarian);
        db.VetProfiles.Add(new VetProfile { TenantId = tenant.Id, Name = u.FullName, Phone = u.PhoneNumber!, Qualification = "B.V.Sc. (DEMO)", RegistrationNumber = "DEMO-0000", ClinicName = tenant.Name, Village = "Sangola", Taluka = "Sangola", District = "Solapur", Services = "DEMO ENTRY — खरा डॉक्टर नाही", Timings = "9:00 - 18:00", HomeVisit = true, IsListed = true, IsVerified = true });
        await db.SaveChangesAsync();
    }

    /// <summary>Development only: one clearly fake dairy with the demo farmer as a member, so the dairy screens can be tried.</summary>
    static async Task EnsureDemoDairyAsync(UserManager<AppUser> users, AppDbContext db, string? password)
    {
        const string email = "dairy@demo.krushimitra.local";
        if (await users.FindByEmailAsync(email) != null) return;
        var tenant = new Tenant { Name = "DEMO दूध डेअरी", Kind = TenantKind.Dairy }; db.Tenants.Add(tenant); await db.SaveChangesAsync();
        var u = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "डेमो डेअरी चालक", PhoneNumber = "9000000008", TenantId = tenant.Id, Village = "Sangola", Taluka = "Sangola", District = "Solapur", PrivacyConsent = true, ConsentAtUtc = DateTime.UtcNow };
        u.PasswordHash = users.PasswordHasher.HashPassword(u, password ?? $"Demo#{Guid.NewGuid():N}aA1!"); // demo only
        var res = await users.CreateAsync(u); if (!res.Succeeded) throw new Exception(string.Join(";", res.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(u, Roles.DairyOwner);
        db.DairyProfiles.Add(new DairyProfile { TenantId = tenant.Id, Name = tenant.Name, Phone = u.PhoneNumber, Village = "Sangola" });
        foreach (var (type, fat, snf, rate) in new[] { (MilkType.Cow, 3.5m, 8.5m, 33m), (MilkType.Buffalo, 6.0m, 9.0m, 47m) })
            db.DairyRates.Add(new DairyRate { TenantId = tenant.Id, MilkType = type, EffectiveFrom = new DateTime(2026, 1, 1), BaseFat = fat, BaseSnf = snf, BaseRate = rate, FatStep = 0.3m, SnfStep = 0.2m });
        var farmer = await users.FindByEmailAsync("farmer@demo.krushimitra.local");
        var digits = new string((farmer?.PhoneNumber ?? "").Where(char.IsDigit).ToArray());
        if (farmer != null && digits.Length >= 10) db.DairyMembers.Add(new DairyMember { TenantId = tenant.Id, Code = 1, Name = farmer.FullName, Phone = digits[^10..], Village = "Sangola", LinkCode = "123456", LinkedTenantId = farmer.TenantId });
        await db.SaveChangesAsync();
    }

    static readonly string[] DemoEmails = new[] { "farmer", "worker", "shop", "trader", "expert", "equip", "vet", "dairy" }.Select(n => $"{n}@demo.krushimitra.local").Append("admin@krushimitra.local").ToArray();

    /// <summary>Development only: keeps the fixed demo accounts on the configured test password. No other account is touched.</summary>
    static async Task SetDemoPasswordsAsync(UserManager<AppUser> users, string password)
    {
        foreach (var email in DemoEmails)
        {
            var u = await users.FindByEmailAsync(email);
            if (u == null || await users.CheckPasswordAsync(u, password)) continue;
            u.PasswordHash = users.PasswordHasher.HashPassword(u, password); u.LockoutEnd = null; u.AccessFailedCount = 0;
            await users.UpdateSecurityStampAsync(u); // saves, and signs out old sessions
        }
    }

    /// <summary>Development-only demo tenants. Never runs in Production. Password comes from config (Seed:DemoPassword) or is generated and logged once.</summary>
    static async Task SeedDemoAsync(IServiceProvider sp, AppDbContext db)
    {
        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var cfg = sp.GetRequiredService<IConfiguration>();
        var log = sp.GetRequiredService<ILogger<AppDbContext>>();
        var configured = cfg["Seed:DemoPassword"];
        if (await users.FindByEmailAsync("farmer@demo.krushimitra.local") != null) { await EnsureDemoVetAsync(users, db, configured); await EnsureDemoDairyAsync(users, db, configured); if (configured != null) await SetDemoPasswordsAsync(users, configured); return; }
        var pwd = configured ?? $"Demo#{Guid.NewGuid():N}"[..14] + "aA1!";
        var pro = await db.SubscriptionPlans.FirstAsync(p => p.Code == "PRO");

        async Task<(Tenant t, AppUser u)> Make(string email, string name, string role, string phone, TenantKind kind, Tenant? tenant = null, Guid? planId = null)
        {
            if (tenant == null) { tenant = new Tenant { Name = name, Kind = kind, IsDemo = true }; db.Tenants.Add(tenant); await db.SaveChangesAsync(); db.TenantSubscriptions.Add(new TenantSubscription { TenantId = tenant.Id, PlanId = planId ?? pro.Id, EndUtc = DateTime.UtcNow.AddYears(1) }); await db.SaveChangesAsync(); }
            var u = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name, TenantId = tenant.Id, Village = "Sangola", Taluka = "Sangola", District = "Solapur", PhoneNumber = phone, PrivacyConsent = true, OnboardingComplete = true };
            u.PasswordHash = users.PasswordHasher.HashPassword(u, pwd); // demo only: a short test password is allowed here, never for real sign-ups
            var res = await users.CreateAsync(u); if (!res.Succeeded) throw new Exception(string.Join(";", res.Errors.Select(e => e.Description)));
            await users.AddToRoleAsync(u, role); return (tenant, u);
        }
        var (tenant, _) = await Make("farmer@demo.krushimitra.local", "रमेश पाटील", Roles.Farmer, "9000000001", TenantKind.Farmer);
        await Make("worker@demo.krushimitra.local", "सुनील मजूर", Roles.FarmWorker, "9000000002", TenantKind.Farmer, tenant);
        var (shopT, _) = await Make("shop@demo.krushimitra.local", "Sangola Krushi Kendra", Roles.ShopOwner, "9000000003", TenantKind.Shop);
        var (traderT, _) = await Make("trader@demo.krushimitra.local", "Jadhav Traders", Roles.Trader, "9000000004", TenantKind.Trader);
        var (expertT, _) = await Make("expert@demo.krushimitra.local", "Dr. Kulkarni", Roles.Expert, "9000000005", TenantKind.Expert);
        var (equipT, _) = await Make("equip@demo.krushimitra.local", "Shinde Tractor Services", Roles.EquipmentProvider, "9000000006", TenantKind.EquipmentProvider);
        await EnsureDemoVetAsync(users, db, pwd);
        await EnsureDemoDairyAsync(users, db, pwd);
        var adminTenant = new Tenant { Name = "KrushiMitra Platform", Kind = TenantKind.Admin }; db.Tenants.Add(adminTenant); await db.SaveChangesAsync();
        var admin = new AppUser { UserName = "admin@krushimitra.local", Email = "admin@krushimitra.local", EmailConfirmed = true, FullName = "Platform Admin", TenantId = adminTenant.Id, Language = "en", PrivacyConsent = true, OnboardingComplete = true };
        admin.PasswordHash = users.PasswordHasher.HashPassword(admin, pwd);
        await users.CreateAsync(admin); await users.AddToRoleAsync(admin, Roles.SuperAdmin);

        var pomegranate = await db.CropMasters.FirstAsync(c => c.NameEn == "Pomegranate");
        var farm = new Farm { TenantId = tenant.Id, Name = "पाटील मळा", SurveyNumber = "Gat 214", Village = "Sangola", Taluka = "Sangola", District = "Solapur", AreaAcres = 6, SoilType = "Medium black", IrrigationSource = "Drip + borewell", AnnualBudget = 400000, Latitude = 17.4388, Longitude = 75.1940 };
        var plot = new Plot { TenantId = tenant.Id, Farm = farm, Name = "Plot A (डाळिंब)", AreaAcres = 3 };
        var crop = new Crop { TenantId = tenant.Id, Plot = plot, CropMaster = pomegranate, Variety = "Bhagwa", Season = "Mrig bahar", SowingDate = DateTime.Today.AddMonths(-14), ExpectedHarvestDate = DateTime.Today.AddMonths(3), PlantCount = 700, ExpectedYieldKg = 18000, GrowthStage = "Fruit development" };
        db.Crops.Add(crop);
        db.InventoryItems.Add(new InventoryItem { TenantId = tenant.Id, Name = "Neem oil 1500ppm", Unit = "L", Category = InventoryCategory.AgriProduct, StockQuantity = 12, AverageCost = 480, MinStock = 5 });
        db.FinanceTransactions.AddRange(
            new FinanceTransaction { TenantId = tenant.Id, Type = TransactionType.Expense, Category = ExpenseCategory.Fertilizers, Amount = 42000, PaidAmount = 42000, CropId = crop.Id, Date = DateTime.Today.AddDays(-40), Description = "DAP + potash" },
            new FinanceTransaction { TenantId = tenant.Id, Type = TransactionType.Expense, Category = ExpenseCategory.Labour, Amount = 18000, PaidAmount = 12000, CropId = crop.Id, Date = DateTime.Today.AddDays(-12), Description = "Pruning labour" });
        // other-party demo data
        db.ShopProfiles.Add(new ShopProfile { TenantId = shopT.Id, Name = "Sangola Krushi Kendra", Village = "Sangola", District = "Solapur", LicenseNo = "DEMO-LIC-001", IsVerified = true, Delivery = true });
        db.ExpertProfiles.Add(new ExpertProfile { TenantId = expertT.Id, Name = "Dr. Kulkarni", Qualification = "M.Sc. (Agri) — demo profile", Specialization = "Pomegranate", District = "Solapur", FeeInr = 200, IsVerified = true });
        db.EquipmentListings.Add(new EquipmentListing { TenantId = equipT.Id, Kind = EquipmentKind.Tractor, Title = "Tractor with rotavator", ServiceArea = "Sangola, Mangalwedha", RatePerHour = 700, RatePerDay = 5000, ProviderName = "Shinde Tractor Services" });
        db.GovSchemes.Add(new GovScheme { Name = "DEMO ENTRY — replace with official scheme", Department = "Demo", Description = "Placeholder so the screen is not empty. Super Admin must add real schemes from official sources.", OfficialUrl = "https://www.india.gov.in/", District = null });
        await db.SaveChangesAsync();
        log.LogWarning("DEV demo users created: farmer/worker/shop/trader/expert/equip@demo.krushimitra.local and admin@krushimitra.local. Password: {Pwd}", configured == null ? pwd : "(from Seed:DemoPassword)");
    }
}
