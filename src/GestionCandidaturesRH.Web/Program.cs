using System.Globalization;
using GestionCandidaturesRH.Web.Data;
using GestionCandidaturesRH.Web.Models;
using GestionCandidaturesRH.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de données : SQL Server via Entity Framework Core ----------
var chaineConnexion = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Chaîne de connexion 'DefaultConnection' introuvable.");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(chaineConnexion));

// ---------- Authentification et rôles (ASP.NET Core Identity) ----------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// ---------- Services métier (injection de dépendances) ----------
builder.Services.Configure<CvStorageOptions>(builder.Configuration.GetSection("CvStorage"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICvStorageService, CvStorageService>();
builder.Services.AddScoped<ICandidatureService, CandidatureService>();
builder.Services.AddScoped<IEntretienService, EntretienService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Création du schéma + données de démonstration
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.InitialiserAsync(scope.ServiceProvider);
}

// Culture française pour l'affichage des dates
var culture = new CultureInfo("fr-FR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = new[] { culture },
    SupportedUICultures = new[] { culture }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Rend la classe Program accessible aux tests d'intégration
public partial class Program { }
