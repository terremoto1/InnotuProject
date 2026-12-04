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
    public TramitesApiController(TramiteService svc) => _svc = svc;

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
        return t is null ? BadRequest(new ApiError(error!)) : CreatedAtAction(nameof(Obtener), new { id = t.Id }, TramiteDto.De(t));
    }

    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Actualizar(int id, TramiteRequest r)
    {
        var (t, error) = await _svc.ActualizarAsync(id, Mapear(r));
        if (t is not null) return Ok(TramiteDto.De(t));
        return error is null ? NotFound(new ApiError("El trámite no existe.")) : BadRequest(new ApiError(error));
    }

    [HttpDelete("{id:int}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Eliminar(int id) =>
        await _svc.EliminarAsync(id) ? NoContent() : NotFound(new ApiError("El trámite no existe."));

    private static Tramite Mapear(TramiteRequest r) =>
        new() { Nombre = r.Nombre ?? "", Descripcion = r.Descripcion ?? "", DuracionMinutos = r.DuracionMinutos, Activo = r.Activo };
}
