using System.Globalization;
using System.Threading.RateLimiting;
using KrushiMitra.Application.Abstractions;
using KrushiMitra.Application.Services;
using KrushiMitra.Domain.Entities;
using KrushiMitra.Persistence;
using KrushiMitra.Web.Security;
using KrushiMitra.Web.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Serilog;
using KrushiMitra.Web;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<FinanceService>();
builder.Services.AddScoped<SprayService>();
builder.Services.AddScoped<FertilizerService>();
builder.Services.AddScoped<LabourService>();
builder.Services.AddScoped<LoanService>();
builder.Services.AddScoped<KrushiMitra.Web.Services.PlanService>();
KrushiMitra.Web.Services.AiRegistration.AddAi(builder.Services, builder.Configuration);
KrushiMitra.Web.Services.PaymentsRegistration.AddPayments(builder.Services, builder.Configuration);
builder.Services.AddMemoryCache(); builder.Services.AddHttpClient("weather", c => c.Timeout = TimeSpan.FromSeconds(10)); builder.Services.AddScoped<KrushiMitra.Web.Services.WeatherService>(); builder.Services.AddHttpClient("market", c => c.Timeout = TimeSpan.FromSeconds(15)); builder.Services.AddScoped<KrushiMitra.Web.Services.MarketDataService>(); builder.Services.AddScoped<KrushiMitra.Web.Controllers.UserManagerAccessor>();

builder.Services.AddIdentity<AppUser, AppRole>(o =>
{
    o.Password.RequiredLength = 8; o.Password.RequireNonAlphanumeric = false; o.Password.RequireUppercase = true;
    o.Lockout.MaxFailedAccessAttempts = 5; o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    o.User.RequireUniqueEmail = true;
}).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders().AddClaimsPrincipalFactory<AppClaimsFactory>().AddErrorDescriber<KrushiMitra.Web.Services.IdentityText>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login"; o.AccessDeniedPath = "/Account/Denied";
    o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromDays(14); o.SlidingExpiration = true;
});

builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1)); // permission/lock changes reach live sessions within a minute
builder.Services.AddLocalization(o => o.ResourcesPath = "Resources");
builder.Services.AddScoped<KrushiMitra.Web.Security.SubscriptionFilter>();
builder.Services.AddControllersWithViews(o => { o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()); o.Filters.AddService<KrushiMitra.Web.Security.SubscriptionFilter>(); o.Filters.AddService<KrushiMitra.Web.Security.MenuGuard>(); })
    .AddViewLocalization().AddDataAnnotationsLocalization(o => o.DataAnnotationLocalizerProvider = (t, f) => f.Create(typeof(SharedResource)));
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o => {
    o.ModelMetadataDetailsProviders.Add(new KrushiMitra.Web.Services.ValidationText());
    o.ModelBinderProviders.Insert(0, new KrushiMitra.Web.Services.BlankNumberBinderProvider());
    // "The value '' is invalid" and friends, as translation keys
    var bind = o.ModelBindingMessageProvider;
    bind.SetValueMustNotBeNullAccessor(_ => "Val.Required"); bind.SetAttemptedValueIsInvalidAccessor((_, _) => "Val.Invalid");
    bind.SetValueIsInvalidAccessor(_ => "Val.Invalid"); bind.SetValueMustBeANumberAccessor(_ => "Val.Invalid");
});

var cultures = new[] { "mr", "hi", "en" }.Select(c => new CultureInfo(c == "mr" ? "mr-IN" : c == "hi" ? "hi-IN" : "en-IN")).ToList();
builder.Services.Configure<RequestLocalizationOptions>(o =>
{
    o.DefaultRequestCulture = new RequestCulture("mr-IN"); o.SupportedCultures = cultures; o.SupportedUICultures = cultures;
    o.RequestCultureProviders = new List<IRequestCultureProvider> { new CookieRequestCultureProvider() };
});

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "x",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("RateLimit:AuthPerMinute", 20), Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddHttpClient("push", c => c.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddHttpClient("schemes", c => { c.Timeout = TimeSpan.FromSeconds(20); c.MaxResponseContentBufferSize = 2_000_000; c.DefaultRequestHeaders.UserAgent.ParseAdd("KrushiMitra-feed/1.0"); });
builder.Services.AddScoped<KrushiMitra.Web.Services.SchemeFeedService>();
builder.Services.AddScoped<KrushiMitra.Web.Services.VapidStore>(); builder.Services.AddScoped<KrushiMitra.Web.Services.IPushSender, KrushiMitra.Web.Services.WebPushSender>();
builder.Services.AddScoped<KrushiMitra.Web.Services.ReminderService>(); builder.Services.AddScoped<KrushiMitra.Web.Services.PushDispatcher>();
builder.Services.AddSingleton<KrushiMitra.Web.Services.ReminderWorker>(); builder.Services.AddHostedService(sp => sp.GetRequiredService<KrushiMitra.Web.Services.ReminderWorker>());
builder.Services.AddScoped<KrushiMitra.Web.Services.VetDirectory>();
builder.Services.AddScoped<KrushiMitra.Web.Services.VisitNotifier>();
builder.Services.AddScoped<KrushiMitra.Web.Services.VetLedger>(); builder.Services.AddScoped<KrushiMitra.Web.Services.VetAccountNotifier>(); builder.Services.AddScoped<KrushiMitra.Web.Services.DairyFarmerService>();
builder.Services.AddScoped<KrushiMitra.Web.Services.ThemeStore>();
builder.Services.AddScoped<KrushiMitra.Web.Services.MenuStore>();
builder.Services.AddScoped<KrushiMitra.Web.Security.MenuGuard>();
// Scripts, styles and icons are compressed over HTTPS too. Pages are not: compressing a page that holds private data
// next to text an outsider can influence lets its size give that data away.
builder.Services.AddResponseCompression(o => { o.EnableForHttps = true; o.MimeTypes = new[] { "text/css", "text/javascript", "application/javascript", "image/svg+xml", "application/manifest+json" }; });
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseResponseCompression();
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); app.UseHttpsRedirection(); }
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff"; h["X-Frame-Options"] = "DENY"; h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(self), microphone=(self), geolocation=(self)";
    h["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; script-src 'self' https://checkout.razorpay.com; frame-src https://api.razorpay.com https://checkout.razorpay.com; connect-src 'self' https://lumberjack.razorpay.com; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    await next();
});
// fonts and versioned files (?v=hash) never change under the same address, so browsers may keep them
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = c => {
    if (c.Context.Request.Query.ContainsKey("v") || c.Context.Request.Path.StartsWithSegments("/fonts")) c.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
    else if (c.Context.Request.Path.StartsWithSegments("/img") || c.Context.Request.Path.StartsWithSegments("/icons")) c.Context.Response.Headers.CacheControl = "public,max-age=604800"; // pictures: a week, not asked again on every page
} });
app.UseRequestLocalization();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
    await DbSeeder.SeedAsync(scope.ServiceProvider, app.Environment.IsDevelopment());

app.Run();
public partial class Program { }
