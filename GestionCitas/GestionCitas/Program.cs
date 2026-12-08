
using System.Security.Cryptography;
using GestionCitas.Helper;
using GestionCitasData.Context;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

if (!builder.Environment.IsDevelopment())
{
    var password = cfg["Admin:Password"];
    var connection = cfg.GetConnectionString("Default");
    var usaClavePorDefecto = connection?.Contains("Password=root", StringComparison.OrdinalIgnoreCase) == true
        || connection?.Contains("Password=cambiar", StringComparison.OrdinalIgnoreCase) == true;

    if (string.IsNullOrWhiteSpace(password)
        || password == "Cambiar123!"
        || string.IsNullOrWhiteSpace(connection)
        || usaClavePorDefecto)
    {
        throw new InvalidOperationException(
            "Configura Admin__Password y ConnectionStrings__Default con secretos propios antes de iniciar en producción.");
    }
}

builder.Services.AddDbContext<CitasDbContext>(options =>
    options.UseMySql(
        cfg.GetConnectionString("Default"),
        new MySqlServerVersion(new Version(8, 0, 36))));

// Lógica de negocio (proyecto GestionCitasData): un servicio por recurso.
builder.Services.AddScoped<TramiteService>();
builder.Services.AddScoped<HorarioService>();
builder.Services.AddScoped<CitaService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<AuditoriaService>();

// Consumo de APIs de otras aplicaciones.
builder.Services.Configure<ExternalApiOptions>(
    cfg.GetSection("ExternalApis"));
builder.Services.Configure<SmtpOptions>(cfg.GetSection("Smtp"));
builder.Services.AddScoped<IGestorCorreo, GestorCorreo>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IExternalApiClient, ExternalApiClient>();

builder.Services.AddControllersWithViews();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("booking", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    // La API devuelve 401/403 en vez de redirigir al login.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }

        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();

var cors = cfg.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
if (cors.Length > 0)
{
    builder.Services.AddCors(options =>
        options.AddPolicy("Api", policy =>
            policy.WithOrigins(cors).AllowAnyHeader().AllowAnyMethod()));
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CitasDbContext>();
    if (db.Database.GetMigrations().Any()) db.Database.Migrate(); else db.Database.EnsureCreated();
    var usuarios = scope.ServiceProvider.GetRequiredService<UsuarioService>();
    var nombreAdmin = cfg["Admin:Nombre"] ?? "Administrador";
    var emailAdmin = cfg["Admin:Email"] ?? "admin@ejemplo.es";
    var passwordAdmin = cfg["Admin:Password"] ?? "Cambiar123!";

    usuarios.AsegurarAdminAsync(nombreAdmin, emailAdmin, passwordAdmin)
        .GetAwaiter()
        .GetResult();
}

// Solo se aceptan orígenes http(s) bien formados (evita inyectar texto en la cabecera CSP).
var embed = (cfg.GetSection("Embed:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
    .Where(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme is "http" or "https")
        && !origin.Any(character => character == ';' || char.IsWhiteSpace(character)))
    .ToArray();

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Use(async (ctx, next) =>
{
    var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
    ctx.Items["csp-nonce"] = nonce;   // lo usan los <script> en línea del layout
    var h = ctx.Response.Headers;
    h["Content-Security-Policy"] = string.Join(
        "; ",
        new[]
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
    if (ctx.Request.Path.StartsWithSegments("/api")
        || ctx.Request.Path.StartsWithSegments("/Account"))
        h["Cache-Control"] = "no-store";   // nada de datos personales en cachés del navegador o de proxies
    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
if (cors.Length > 0) app.UseCors("Api");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapControllers();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
