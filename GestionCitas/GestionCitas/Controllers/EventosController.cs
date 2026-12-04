using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace GestionCitas.Controllers;

/// <summary>Página del registro de eventos (los datos llegan por /api/eventos).</summary>
[Authorize(Roles = "Admin")]
public class EventosController : Controller
{
    public IActionResult Index() => View();
}
