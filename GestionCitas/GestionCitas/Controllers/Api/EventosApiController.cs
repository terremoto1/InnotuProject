using GestionCitas.Models;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionCitas.Controllers.Api;

[ApiController, Route("api/eventos"), Authorize(Roles = "Admin")]
public class EventosApiController : ControllerBase
{
    private readonly AuditoriaService _audit;
    public EventosApiController(AuditoriaService audit)
    {
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(string? tipo, int max = 200)
    {
        var eventos = await _audit.ListarAsync(tipo, Math.Clamp(max, 1, 500));
        return Ok(eventos.Select(EventoDto.De));
    }

    [HttpGet("tipos")]
    public IActionResult Tipos()
    {
        return Ok(TipoEvento.Todos);
    }
}
