using System.Security.Claims;
using GestionCitas.Helper;
using GestionCitasData.Models;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace GestionCitas.Controllers;

public class AccountController : Controller
{
    private readonly UsuarioService _usuarios;
    private readonly AuditoriaService _audit;
    public AccountController(UsuarioService usuarios, AuditoriaService audit) { _usuarios = usuarios; _audit = audit; }

    private Task EntrarAsync(Usuario u)
    {
        var id = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Name, u.Nombre),
            new Claim(ClaimTypes.Email, u.Email), new Claim(ClaimTypes.Role, u.Rol)
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(new ClaimsPrincipal(id));
    }

    [HttpGet, EnableRateLimiting("auth")] public IActionResult Login() => View();

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(string email, string password)
    {
        var u = await _usuarios.AutenticarAsync(email, password);
        if (u is null)
        {
            await _audit.AuditarAsync(HttpContext, TipoEvento.LoginFallido, "Credenciales incorrectas", email: (email ?? "").Trim());
            ViewData["Error"] = "Correo o contraseña incorrectos.";
            return View();
        }
        await EntrarAsync(u);
        await _audit.AuditarAsync(HttpContext, TipoEvento.LoginOk, usuarioId: u.Id, email: u.Email);
        return Redirect("/");
    }

    [HttpGet, EnableRateLimiting("auth")] public IActionResult Registro() => View();

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Registro(string nombre, string email, string password, string confirmar)
    {
        var (nuevo, error) = await _usuarios.RegistrarAsync(nombre, email, password, confirmar);
        if (error is not null) { 
            ViewData["Error"] = error;
            ViewData["Nombre"] = nombre; 
            ViewData["Email"] = email; 
            return View();
        }

        await _audit.AuditarAsync(HttpContext, TipoEvento.Registro, nuevo is null ? "Correo ya registrado (sin cambios)" : "Cuenta creada",
            usuarioId: nuevo?.Id, email: (email ?? "").Trim().ToLowerInvariant());
        // Mismo mensaje exista o no la cuenta: no se puede averiguar qué correos están registrados.
        TempData["Msg"] = "Si el correo no estaba registrado, tu cuenta ya está creada. Inicia sesión para continuar.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _audit.AuditarAsync(HttpContext, TipoEvento.Logout);
        await HttpContext.SignOutAsync();
        return Redirect("/");
    }
}
