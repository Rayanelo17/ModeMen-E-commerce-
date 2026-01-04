using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Identity;
using ModeMen.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Serilog;

using System.Globalization;
var builder = WebApplication.CreateBuilder(args);

// Force currency to MAD (Moroccan Dirham) with French formatting
var culture = new CultureInfo("fr-MA");
culture.NumberFormat.CurrencySymbol = "MAD";
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

// Serilog configuration
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=ModeMenDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders()
.AddDefaultUI();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Increase upload size limits for forms (Kestrel)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    // 5 MB per multipart body
    options.MultipartBodyLengthLimit = 5 * 1024 * 1024;
});

// Sessions for Cart
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options => { options.IdleTimeout = TimeSpan.FromMinutes(60); });

// App services
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<ModeMen.Web.Services.ICartService, ModeMen.Web.Services.SessionCartService>();
builder.Services.AddTransient<Microsoft.AspNetCore.Identity.UI.Services.IEmailSender, ModeMen.Infrastructure.Services.EmailSender>();
// Payment provider selection
var provider = builder.Configuration["Payments:Provider"] ?? "Fake";
if (string.Equals(provider, "Stripe", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<ModeMen.Web.Services.IStripeService, ModeMen.Web.Services.StripeService>();
}
else
{
    builder.Services.AddSingleton<ModeMen.Web.Services.IPaymentService, ModeMen.Web.Services.FakePaymentService>();
}

var app = builder.Build();

// Apply migrations, seed sample data and roles/admin
await app.Services.MigrateAndSeedAsync(app.Configuration);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();



app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // Identity UI

app.Run();

