using Microsoft.AspNetCore.Mvc;
namespace GestionCitas.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
}
