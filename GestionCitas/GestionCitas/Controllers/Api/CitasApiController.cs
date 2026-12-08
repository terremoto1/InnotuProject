using GestionCitas.Helper;
using GestionCitas.Models;
using GestionCitasData.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace GestionCitas.Controllers.Api;

[ApiController, Route("api/citas")]
public class CitasApiController : ControllerBase
{
    private readonly CitaService _citas;
    private readonly IExternalApiClient _ext;
    private readonly IConfiguration _cfg;
    private readonly AuditoriaService _audit;
    private readonly IGestorCorreo _correo;

    public CitasApiController(
        CitaService citas,
        IExternalApiClient ext,
        IConfiguration cfg,
        AuditoriaService audit,
        IGestorCorreo correo)
    {
        _citas = citas;
        _ext = ext;
        _cfg = cfg;
        _audit = audit;
        _correo = correo;
    }

    /// <summary>Horas del día con su disponibilidad para un trámite (tiene en cuenta su duración y las demás citas).</summary>
    [HttpGet("disponibilidad")]
    public async Task<IActionResult> Disponibilidad(string fecha, int tramiteId)
    {
        if (!HorarioService.TryParseFecha(fecha, out var f))
        {
            return BadRequest(new ApiError("Fecha no válida."));
        }

        var slots = await _citas.DisponiblesAsync(f, tramiteId);
        return slots is null
            ? NotFound(new ApiError("El trámite no existe."))
            : Ok(slots);
    }

    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Listar(string? fecha)
    {
        DateOnly? f = null;
        if (!string.IsNullOrEmpty(fecha))
        {
            if (!HorarioService.TryParseFecha(fecha, out var d))
            {
                return BadRequest(new ApiError("Fecha no válida."));
            }

            f = d;
        }

        return Ok((await _citas.ListarAsync(f)).Select(CitaDto.De));
    }

    [HttpGet("mias"), Authorize]
    public async Task<IActionResult> Mias()
    {
        var citas = await _citas.ListarAsync(null, User.UserId());
        return Ok(citas.Select(CitaDto.De));
    }

    [HttpPost, EnableRateLimiting("booking")]
    public async Task<IActionResult> Reservar(ReservaRequest req)
    {
        if (!HorarioService.TryParseFecha(req.Fecha, out var fecha)
            || !TimeOnly.TryParse(req.Hora, out var hora))
        {
            return BadRequest(new ApiError("Fecha u hora no válidas."));
        }

        if (string.IsNullOrWhiteSpace(req.Nombre) || req.Nombre.Length > 150)
        {
            return BadRequest(new ApiError("Escribe tu nombre."));
        }

        var uid = User.UserId();
        if (uid is null && _cfg.GetValue<bool>("Reservas:RequiereRegistro"))
        {
            return Unauthorized(new ApiError("Inicia sesión o crea una cuenta para reservar."));
        }

        var email = string.IsNullOrWhiteSpace(req.Email)
            ? User.FindFirstValue(ClaimTypes.Email)
            : req.Email;
        var (cita, error, tokenCancelacion) = await _citas.ReservarAsync(
            fecha,
            hora,
            req.TramiteId,
            req.Nombre,
            email,
            uid);

        if (cita is null)
        {
            return Conflict(new ApiError(error!));
        }

        var detalle = $"Cita {cita.Id}: {cita.Fecha:yyyy-MM-dd} "
            + $"{cita.Hora:HH:mm}–{cita.HoraFin:HH:mm}, trámite {cita.TramiteId}";
        await _audit.AuditarAsync(
            HttpContext,
            TipoEvento.CitaCreada,
            detalle,
            email: cita.Email);
        await _ext.NotificarCitaAsync(cita);

        if (tokenCancelacion is not null)
        {
            var link = Url.ActionLink(
                nameof(CancelarAnonima),
                "CitasApi",
                new { id = cita.Id, token = tokenCancelacion });

            if (link is not null)
            {
                await _correo.EnviarEnlaceCancelacionAsync(cita, tokenCancelacion, link);
            }
        }

        return Ok(new { id = cita.Id });
    }

    [HttpGet("{id:int}/cancelar")]
    public IActionResult ConfirmarCancelacionAnonima(int id, string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return NotFound();
        }

        var action = Url.ActionLink(
            nameof(CancelarAnonima),
            "CitasApi",
            new { id, token });
        var safeAction = System.Net.WebUtility.HtmlEncode(action);
        var safeToken = System.Net.WebUtility.HtmlEncode(token);
        var html = $"""
            <!doctype html>
            <html lang="es">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>Cancelar cita</title>
            </head>
            <body>
                <main>
                    <h1>Cancelar cita</h1>
                    <p>Confirma si quieres cancelar esta cita.</p>
                    <form method="post" action="{safeAction}">
                        <input type="hidden" name="token" value="{safeToken}">
                        <button type="submit">Cancelar cita</button>
                    </form>
                </main>
            </body>
            </html>
            """;

        return Content(html, "text/html; charset=utf-8");
    }

    [HttpPost("{id:int}/cancelar")]
    public async Task<IActionResult> CancelarAnonima(int id, [FromForm] string token)
    {
        var resultado = await _citas.CancelarAnonimaAsync(id, token);
        if (resultado == CancelarResultado.Ok)
        {
            await _audit.AuditarAsync(
                HttpContext,
                TipoEvento.CitaCancelada,
                $"Cita {id} cancelada mediante enlace anónimo");
            return Content("La cita se ha cancelado correctamente.", "text/plain; charset=utf-8");
        }

        return resultado == CancelarResultado.Pasada
            ? BadRequest(new ApiError("No se pueden cancelar citas pasadas."))
            : NotFound(new ApiError("El enlace no es válido, ya se usó o ha caducado."));
    }

    [HttpDelete("{id:int}"), Authorize]
    public async Task<IActionResult> Cancelar(int id)
    {
        var resultado = await _citas.CancelarAsync(
            id,
            User.UserId() ?? 0,
            User.IsInRole("Admin"));
        if (resultado == CancelarResultado.Ok)
        {
            var detalle = $"Cita {id}" + (User.IsInRole("Admin") ? " (por administración)" : "");
            await _audit.AuditarAsync(HttpContext, TipoEvento.CitaCancelada, detalle);
        }

        return resultado switch
        {
            CancelarResultado.Ok => (IActionResult)NoContent(),
            CancelarResultado.NoExiste => NotFound(new ApiError("La cita no existe.")),
            CancelarResultado.Pasada => BadRequest(new ApiError("No se pueden cancelar citas pasadas.")),
            _ => StatusCode(403, new ApiError("No puedes cancelar esta cita."))
        };
    }
}
