using GestionCitas.Helper;
using GestionCitasData.Context;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

builder.Services.AddDbContext<CitasDbContext>(o =>
    o.UseMySql(cfg.GetConnectionString("Default"), new MySqlServerVersion(new Version(8, 0, 36))));

// Lógica de negocio (proyecto GestionCitasData): un servicio por recurso.
builder.Services.AddScoped<TramiteService>();
builder.Services.AddScoped<HorarioService>();
builder.Services.AddScoped<CitaService>();
builder.Services.AddScoped<UsuarioService>();

// Consumo de APIs de otras aplicaciones.
builder.Services.Configure<ExternalApiOptions>(cfg.GetSection("ExternalApis"));
builder.Services.AddHttpClient();
builder.Services.AddScoped<IExternalApiClient, ExternalApiClient>();

builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    // La API devuelve 401/403 en vez de redirigir al login.
    o.Events.OnRedirectToLogin = ctx => { if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = 401; else ctx.Response.Redirect(ctx.RedirectUri); return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();

var cors = cfg.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
if (cors.Length > 0)
    builder.Services.AddCors(o => o.AddPolicy("Api", p => p.WithOrigins(cors).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CitasDbContext>();
    if (db.Database.GetMigrations().Any()) db.Database.Migrate(); else db.Database.EnsureCreated();
    scope.ServiceProvider.GetRequiredService<UsuarioService>()
        .AsegurarAdminAsync(cfg["Admin:Nombre"] ?? "Administrador", cfg["Admin:Email"] ?? "admin@ejemplo.es", cfg["Admin:Password"] ?? "Cambiar123!")
        .GetAwaiter().GetResult();
}

var embed = cfg.GetSection("Embed:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'self' " + string.Join(' ', embed);
    await next();
});

app.UseStaticFiles();
app.UseRouting();
if (cors.Length > 0) app.UseCors("Api");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
