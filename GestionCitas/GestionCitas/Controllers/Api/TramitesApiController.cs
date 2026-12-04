using GestionCitas.Helper;
using GestionCitas.Models;
using GestionCitasData.Models;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace GestionCitas.Controllers.Api;

[ApiController, Route("api/tramites")]
public class TramitesApiController : ControllerBase
{
    private readonly TramiteService _svc;
    private readonly AuditoriaService _audit;
    public TramitesApiController(TramiteService svc, AuditoriaService audit) { _svc = svc; _audit = audit; }

    /// <summary>Trámites activos. Con ?todos=true (solo admin) incluye los inactivos.</summary>
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] bool todos = false)
    {
        if (todos && !User.IsInRole("Admin")) return Forbid();
        return Ok((await _svc.ListarAsync(todos)).Select(TramiteDto.De));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id)
    {
        var t = await _svc.ObtenerAsync(id);
        return t is null ? NotFound(new ApiError("El trámite no existe.")) : Ok(TramiteDto.De(t));
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Crear(TramiteRequest r)
    {
        var (t, error) = await _svc.CrearAsync(Mapear(r));
        if (t is null) return BadRequest(new ApiError(error!));
        await _audit.AuditarAsync(HttpContext, TipoEvento.TramiteCreado, $"Trámite {t.Id}: {t.Nombre}");
        return CreatedAtAction(nameof(Obtener), new { id = t.Id }, TramiteDto.De(t));
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Actualizar(int id, TramiteRequest r)
    {
        var (t, error) = await _svc.ActualizarAsync(id, Mapear(r));
        if (t is not null)
        {
            await _audit.AuditarAsync(HttpContext, TipoEvento.TramiteModificado, $"Trámite {t.Id}: {t.Nombre} ({t.DuracionMinutos} min, {(t.Activo ? "activo" : "inactivo")})");
            return Ok(TramiteDto.De(t));
        }
        return error is null ? NotFound(new ApiError("El trámite no existe.")) : BadRequest(new ApiError(error));
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Eliminar(int id)
    {
        if (!await _svc.EliminarAsync(id)) return NotFound(new ApiError("El trámite no existe."));
        await _audit.AuditarAsync(HttpContext, TipoEvento.TramiteEliminado, $"Trámite {id}");
        return NoContent();
    }

    private static Tramite Mapear(TramiteRequest r) =>
        new() { Nombre = r.Nombre ?? "", Descripcion = r.Descripcion ?? "", DuracionMinutos = r.DuracionMinutos, Activo = r.Activo };
}
