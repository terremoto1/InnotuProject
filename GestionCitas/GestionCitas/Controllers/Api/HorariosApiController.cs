using GestionCitas.Helper;
using GestionCitas.Models;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionCitas.Controllers.Api;

[ApiController, Route("api/horarios")]
public class HorariosApiController : ControllerBase
{
    private readonly HorarioService _svc;
    private readonly AuditoriaService _audit;
    public HorariosApiController(HorarioService svc, AuditoriaService audit)
    {
        _svc = svc;
        _audit = audit;
    }

    /// <summary>Franjas horarias de un día (yyyy-MM-dd).</summary>
    [HttpGet("{fecha}")]
    public async Task<IActionResult> Rangos(string fecha)
    {
        if (!HorarioService.TryParseFecha(fecha, out var fechaParseada))
        {
            return BadRequest(new ApiError("Fecha no válida."));
        }

        var rangos = await _svc.GetRangosAsync(fechaParseada);
        return Ok(rangos);
    }

    [HttpPut("{fecha}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Guardar(string fecha, [FromBody] List<RangoDto> rangos)
    {
        if (!HorarioService.TryParseFecha(fecha, out var fechaParseada))
        {
            return BadRequest(new ApiError("Fecha no válida."));
        }

        var error = await _svc.GuardarRangosAsync(fechaParseada, rangos);
        if (error is not null)
        {
            return BadRequest(new ApiError(error));
        }

        await _audit.AuditarAsync(HttpContext, TipoEvento.HorarioModificado,
            $"{fechaParseada:yyyy-MM-dd}: "
            + (rangos.Count == 0
                ? "día cerrado"
                : string.Join(", ", rangos.Select(r => $"{r.From}–{r.To} ({r.Step} min)"))));
        return NoContent();
    }

    /// <summary>Días del mes que tienen horas disponibles.</summary>
    [HttpGet("disponibilidad")]
    public async Task<IActionResult> Disponibilidad(int year, int month, int duracionMinutos = 1)
    {
        if (month is < 1 or > 12 || year is < 2000 or > 2100 || duracionMinutos is < 1 or > 480)
        {
            return BadRequest(new ApiError("Mes no válido."));
        }

        var dias = await _svc.DiasDisponiblesAsync(year, month, duracionMinutos);
        return Ok(dias);
    }
}
