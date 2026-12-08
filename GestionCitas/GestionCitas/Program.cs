
using System.Security.Cryptography;
using GestionCitas.Helper;
using GestionCitasData.Context;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

if (!builder.Environment.IsDevelopment())
{
    var password = cfg["Admin:Password"];
    var connection = cfg.GetConnectionString("Default");
    if (string.IsNullOrWhiteSpace(password) || password == "Cambiar123!" ||
        string.IsNullOrWhiteSpace(connection) || connection.Contains("Password=root", StringComparison.OrdinalIgnoreCase) || connection.Contains("Password=cambiar", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Configura Admin__Password y ConnectionStrings__Default con secretos propios antes de iniciar en producción.");
}

builder.Services.AddDbContext<CitasDbContext>(o =>
    o.UseMySql(cfg.GetConnectionString("Default"), new MySqlServerVersion(new Version(8, 0, 36))));

// Lógica de negocio (proyecto GestionCitasData): un servicio por recurso.
builder.Services.AddScoped<TramiteService>();
builder.Services.AddScoped<HorarioService>();
builder.Services.AddScoped<CitaService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<AuditoriaService>();

// Consumo de APIs de otras aplicaciones.
builder.Services.Configure<ExternalApiOptions>(cfg.GetSection("ExternalApis"));
builder.Services.AddHttpClient();
builder.Services.AddScoped<IExternalApiClient, ExternalApiClient>();

builder.Services.AddControllersWithViews();
builder.Services.Configure<ForwardedHeadersOptions>(o => o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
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

// Solo se aceptan orígenes http(s) bien formados (evita inyectar texto en la cabecera CSP).
var embed = (cfg.GetSection("Embed:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
    .Where(o => Uri.TryCreate(o, UriKind.Absolute, out var u) && (u.Scheme is "http" or "https") && !o.Any(c => c == ';' || char.IsWhiteSpace(c)))
    .ToArray();

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }

app.Use(async (ctx, next) =>
{
    var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
    ctx.Items["csp-nonce"] = nonce;   // lo usan los <script> en línea del layout
    var h = ctx.Response.Headers;
    h["Content-Security-Policy"] = string.Join("; ", new[]
    {
        "default-src 'self'",
        $"script-src 'self' 'nonce-{nonce}'",
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
        "font-src 'self' https://fonts.gstatic.com",
        "img-src 'self' data:",
        "connect-src 'self'",
        "object-src 'none'",
        "base-uri 'self'",
        "form-action 'self'",
        "frame-ancestors 'self' " + string.Join(' ', embed)
    });
    h["X-Content-Type-Options"] = "nosniff";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/Account"))
        h["Cache-Control"] = "no-store";   // nada de datos personales en cachés del navegador o de proxies
    await next();
});

app.UseStaticFiles();
app.UseRouting();
if (cors.Length > 0) app.UseCors("Api");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
