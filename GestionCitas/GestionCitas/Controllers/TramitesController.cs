using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace GestionCitas.Controllers;

/// <summary>Página de administración de trámites (los datos llegan por /api/tramites).</summary>
[Authorize(Roles = "Admin")]
public class TramitesController : Controller
{
    public IActionResult Index() => View();
}
