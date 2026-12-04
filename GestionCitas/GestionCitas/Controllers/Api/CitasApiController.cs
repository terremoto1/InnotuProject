using GestionCitas.Helper;
using GestionCitas.Models;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace GestionCitas.Controllers.Api;

[ApiController, Route("api/citas")]
public class CitasApiController : ControllerBase
{
    private readonly CitaService _citas;
    private readonly IExternalApiClient _ext;
    private readonly IConfiguration _cfg;
    private readonly AuditoriaService _audit;
    public CitasApiController(CitaService citas, IExternalApiClient ext, IConfiguration cfg, AuditoriaService audit) { _citas = citas; _ext = ext; _cfg = cfg; _audit = audit; }

    /// <summary>Horas del día con su disponibilidad para un trámite (tiene en cuenta su duración y las demás citas).</summary>
    [HttpGet("disponibilidad")]
    public async Task<IActionResult> Disponibilidad(string fecha, int tramiteId)
    {
        if (!HorarioService.TryParseFecha(fecha, out var f)) return BadRequest(new ApiError("Fecha no válida."));
        var slots = await _citas.DisponiblesAsync(f, tramiteId);
        return slots is null ? NotFound(new ApiError("El trámite no existe.")) : Ok(slots);
    }

    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Listar(string? fecha)
    {
        DateOnly? f = null;
        if (!string.IsNullOrEmpty(fecha))
        {
            if (!HorarioService.TryParseFecha(fecha, out var d)) return BadRequest(new ApiError("Fecha no válida."));
            f = d;
        }
        return Ok((await _citas.ListarAsync(f)).Select(CitaDto.De));
    }

    [HttpGet("mias"), Authorize]
    public async Task<IActionResult> Mias() =>
        Ok((await _citas.ListarAsync(null, User.UserId())).Select(CitaDto.De));

    [HttpPost]
    public async Task<IActionResult> Reservar(ReservaRequest req)
    {
        if (!HorarioService.TryParseFecha(req.Fecha, out var f) || !TimeOnly.TryParse(req.Hora, out var h))
            return BadRequest(new ApiError("Fecha u hora no válidas."));
        if (string.IsNullOrWhiteSpace(req.Nombre) || req.Nombre.Length > 150) return BadRequest(new ApiError("Escribe tu nombre."));

        var uid = User.UserId();
        if (uid is null && _cfg.GetValue<bool>("Reservas:RequiereRegistro"))
            return Unauthorized(new ApiError("Inicia sesión o crea una cuenta para reservar."));

        var (cita, error) = await _citas.ReservarAsync(f, h, req.TramiteId, req.Nombre, string.IsNullOrWhiteSpace(req.Email) ? User.FindFirstValue(ClaimTypes.Email) : req.Email, uid);
        if (cita is null) return Conflict(new ApiError(error!));
        await _audit.AuditarAsync(HttpContext, TipoEvento.CitaCreada, $"Cita {cita.Id}: {cita.Fecha:yyyy-MM-dd} {cita.Hora:HH:mm}–{cita.HoraFin:HH:mm}, trámite {cita.TramiteId}", email: cita.Email);
        await _ext.NotificarCitaAsync(cita);
        return Ok(new { id = cita.Id });
    }

    [HttpDelete("{id:int}"), Authorize]
    public async Task<IActionResult> Cancelar(int id)
    {
        var r = await _citas.CancelarAsync(id, User.UserId() ?? 0, User.IsInRole("Admin"));
        if (r == CancelarResultado.Ok)
            await _audit.AuditarAsync(HttpContext, TipoEvento.CitaCancelada, $"Cita {id}" + (User.IsInRole("Admin") ? " (por administración)" : ""));
        return r switch
        {
            CancelarResultado.Ok => (IActionResult)NoContent(),
            CancelarResultado.NoExiste => NotFound(new ApiError("La cita no existe.")),
            CancelarResultado.Pasada => BadRequest(new ApiError("No se pueden cancelar citas pasadas.")),
            _ => StatusCode(403, new ApiError("No puedes cancelar esta cita."))
        };
    }
}
