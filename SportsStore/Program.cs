using Serilog;
using Serilog.Context;
using Stripe;
using Microsoft.EntityFrameworkCore;
using SportsStore.Models;
using SportsStore.Services;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog with structured enrichment
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("ServiceName", "SportsStore"));

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<StoreDbContext>(opts => {
    opts.UseSqlServer(
        builder.Configuration["ConnectionStrings:SportsStoreConnection"]);
});

builder.Services.AddScoped<IStoreRepository, EFStoreRepository>();
builder.Services.AddScoped<IOrderRepository, EFOrderRepository>();

builder.Services.AddRazorPages();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddScoped<Cart>(sp => SessionCart.GetCart(sp));
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddServerSideBlazor();
builder.Services.AddScoped<IStripePaymentService, StripePaymentService>();

builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration["ConnectionStrings:IdentityConnection"]));

builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();

var stripeOptions = builder.Configuration.GetSection("Stripe").Get<StripeOptions>() ?? new StripeOptions();

var app = builder.Build();

app.Use(async (context, next) => {
    var correlationId = context.TraceIdentifier ?? Guid.NewGuid().ToString();
    if (string.IsNullOrWhiteSpace(context.TraceIdentifier)) {
        context.TraceIdentifier = correlationId;
    }

    var userName = context.User?.Identity?.IsAuthenticated == true
        ? context.User.Identity.Name ?? "unknown"
        : "anonymous";

    using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
    using (Serilog.Context.LogContext.PushProperty("UserName", userName)) {
        await next();
    }
});

if (app.Environment.IsProduction()) {
    app.UseExceptionHandler("/error");
}

if (!string.IsNullOrWhiteSpace(stripeOptions.SecretKey) &&
    !stripeOptions.SecretKey.StartsWith("sk_test", StringComparison.OrdinalIgnoreCase)) {
    throw new InvalidOperationException("Stripe secret key must be a test key (sk_test_...).");
}
if (!string.IsNullOrWhiteSpace(stripeOptions.PublishableKey) &&
    !stripeOptions.PublishableKey.StartsWith("pk_test", StringComparison.OrdinalIgnoreCase)) {
    throw new InvalidOperationException("Stripe publishable key must be a test key (pk_test_...).");
}

if (string.IsNullOrWhiteSpace(stripeOptions.SecretKey)) {
    app.Logger.LogWarning("Stripe secret key missing; checkout will fail until Stripe__SecretKey is provided.");
} else {
    StripeConfiguration.ApiKey = stripeOptions.SecretKey;
}

app.UseRequestLocalization(opts => {
    opts.AddSupportedCultures("en-US")
    .AddSupportedUICultures("en-US")
    .SetDefaultCulture("en-US");
});

app.UseStaticFiles();
app.UseSerilogRequestLogging();
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute("catpage",
    "{category}/Page{productPage:int}",
    new { Controller = "Home", action = "Index" });

app.MapControllerRoute("page", "Page{productPage:int}",
    new { Controller = "Home", action = "Index", productPage = 1 });

app.MapControllerRoute("category", "{category}",
    new { Controller = "Home", action = "Index", productPage = 1 });

app.MapControllerRoute("pagination",
    "Products/Page{productPage}",
    new { Controller = "Home", action = "Index", productPage = 1 });

app.MapDefaultControllerRoute();
app.MapRazorPages();
app.MapBlazorHub();
app.MapFallbackToPage("/admin/{*catchall}", "/Admin/Index");

var boundUrls = app.Urls.Any() ? string.Join(", ", app.Urls) : "configured via environment";
app.Logger.LogInformation("Application startup complete. Environment: {Environment}. Listening on: {Urls}",
    app.Environment.EnvironmentName, boundUrls);

SeedData.EnsurePopulated(app);
IdentitySeedData.EnsurePopulated(app);

app.Run();
