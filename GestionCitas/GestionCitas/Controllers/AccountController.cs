using System.Security.Claims;
using GestionCitasData.Models;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
namespace GestionCitas.Controllers;

public class AccountController : Controller
{
    private readonly UsuarioService _usuarios;
    public AccountController(UsuarioService usuarios) => _usuarios = usuarios;

    private Task EntrarAsync(Usuario u)
    {
        var id = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Name, u.Nombre),
            new Claim(ClaimTypes.Email, u.Email), new Claim(ClaimTypes.Role, u.Rol)
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(new ClaimsPrincipal(id));
    }

    [HttpGet] public IActionResult Login() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var u = await _usuarios.AutenticarAsync(email, password);
        if (u is null) { ViewData["Error"] = "Correo o contraseña incorrectos."; return View(); }
        await EntrarAsync(u);
        return Redirect("/");
    }

    [HttpGet] public IActionResult Registro() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(string nombre, string email, string password, string confirmar)
    {
        var (u, error) = await _usuarios.RegistrarAsync(nombre, email, password, confirmar);
        if (u is null) { ViewData["Error"] = error; ViewData["Nombre"] = nombre; ViewData["Email"] = email; return View(); }
        await EntrarAsync(u);
        TempData["Msg"] = "Cuenta creada. ¡Bienvenido!";
        return Redirect("/");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return Redirect("/");
    }
}
