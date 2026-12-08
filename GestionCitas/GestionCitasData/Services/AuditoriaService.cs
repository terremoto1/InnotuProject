using GestionCitasData.Context;
using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GestionCitasData.Services;

public static class TipoEvento
{
    public const string LoginOk = "LoginOk", LoginFallido = "LoginFallido", Logout = "Logout", Registro = "Registro",
        CitaCreada = "CitaCreada", CitaCancelada = "CitaCancelada", HorarioModificado = "HorarioModificado",
        TramiteCreado = "TramiteCreado", TramiteModificado = "TramiteModificado", TramiteEliminado = "TramiteEliminado";

    public static readonly string[] Todos =
    {
        LoginOk, LoginFallido, Logout, Registro, CitaCreada, CitaCancelada, HorarioModificado, TramiteCreado, TramiteModificado, TramiteEliminado
    };
}

/// <summary>
/// Guarda cada evento en la tabla RegistrosEvento y en el log de la aplicación.
/// Usa su propio DbContext para que un fallo al auditar nunca afecte a la operación principal.
/// </summary>
public class AuditoriaService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<AuditoriaService> _log;
    public AuditoriaService(IServiceScopeFactory scopes, ILogger<AuditoriaService> log)
    {
        _scopes = scopes;
        _log = log;
    }

    private static string? Limpia(string? s, int max)
    {
        if (string.IsNullOrEmpty(s))
        {
            return null;
        }

        s = s.ReplaceLineEndings(" ");           // evita falsear líneas del log
        return s.Length <= max
            ? s
            : s[..max];
    }

    public async Task RegistrarAsync(string tipo, string? detalle = null, int? usuarioId = null, string? email = null, string? ip = null)
    {
        var e = new RegistroEvento
        {
            Tipo = Limpia(tipo, 40) ?? "Desconocido", UsuarioId = usuarioId, UsuarioEmail = Limpia(email, 150),
            Ip = Limpia(ip, 45), Detalle = Limpia(detalle, 400)
        };
        _log.LogInformation("AUDITORIA {Tipo} usuario={Usuario} ip={Ip} {Detalle}", e.Tipo, e.UsuarioEmail ?? "-", e.Ip ?? "-", e.Detalle ?? "");
        try
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CitasDbContext>();
            db.RegistrosEvento.Add(e);
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "No se pudo guardar el evento de auditoría {Tipo}", e.Tipo);
        }
    }

    public async Task<List<RegistroEvento>> ListarAsync(string? tipo, int max = 200)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CitasDbContext>();
        var q = db.RegistrosEvento.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tipo)) q = q.Where(e => e.Tipo == tipo);
        return await q.OrderByDescending(e => e.FechaUtc).ThenByDescending(e => e.Id).Take(max).ToListAsync();
    }
}
