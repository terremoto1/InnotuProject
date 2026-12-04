using System.Security.Claims;
using GestionCitasData.Services;
namespace GestionCitas.Helper;

public static class AuditoriaExtensions
{
    /// <summary>Registra un evento tomando usuario e IP de la petición actual.</summary>
    public static Task AuditarAsync(this AuditoriaService a, HttpContext ctx, string tipo, string? detalle = null, int? usuarioId = null, string? email = null) =>
        a.RegistrarAsync(tipo, detalle, usuarioId ?? ctx.User.UserId(), email ?? ctx.User.FindFirstValue(ClaimTypes.Email), ctx.Connection.RemoteIpAddress?.ToString());
}
