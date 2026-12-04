using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace GestionCitas.Controllers;

/// <summary>Páginas de citas (los datos llegan por /api/citas).</summary>
public class CitasController : Controller
{
    [Authorize] public IActionResult Mias() => View();
    [Authorize(Roles = "Admin")] public IActionResult Admin() => View();
}
