using GestionCitasData.Context;
using GestionCitasData.Helpers;
using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace GestionCitasData.Services;

public record SlotDto(string Hora, bool Libre);

public enum CancelarResultado { Ok, NoExiste, Prohibido, Pasada }
public record CancelacionAnonima(Cita Cita, string Token);

public class CitaService
{
    private readonly CitasDbContext _db;
    private readonly HorarioService _horarios;
    public CitaService(CitasDbContext db, HorarioService horarios)
    {
        _db = db;
        _horarios = horarios;
    }

    /// <summary>Todas las horas de inicio del día; Libre=false si la cita (con la duración del trámite) no cabe o choca con otra.</summary>
    public async Task<List<SlotDto>?> DisponiblesAsync(DateOnly fecha, int tramiteId)
    {
        var tramite = await _db.Tramites
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == tramiteId && x.Activo);
        if (tramite is null)
        {
            return null;
        }

        var rangos = await _horarios.GetRangosAsync(fecha);
        var citas = await _db.Citas
            .AsNoTracking()
            .Where(c => c.Fecha == fecha)
            .Select(c => new { c.Hora, c.HoraFin })
            .ToListAsync();
        var hoy = RelojMadrid.Hoy;
        var ahora = RelojMadrid.Hora;

        return HorarioService.GenerarSlots(rangos).Select(h =>
        {
            var fin = h.AddMinutes(tramite.DuracionMinutos);
            var libre = fecha >= hoy && !(fecha == hoy && h <= ahora)
                && HorarioService.CabeEnRangos(h, tramite.DuracionMinutos, rangos)
                && !citas.Any(c => c.Hora < fin && c.HoraFin > h);
            return new SlotDto(h.ToString("HH:mm"), libre);
        }).ToList();
    }

    public async Task<List<Cita>> ListarAsync(DateOnly? fecha = null, int? usuarioId = null)
    {
        var consulta = _db.Citas
            .AsNoTracking()
            .Include(c => c.Tramite)
            .AsQueryable();

        if (fecha.HasValue)
        {
            consulta = consulta.Where(c => c.Fecha == fecha.Value);
        }

        if (usuarioId.HasValue)
        {
            consulta = consulta.Where(c => c.UsuarioId == usuarioId.Value);
        }

        return await consulta
            .OrderBy(c => c.Fecha)
            .ThenBy(c => c.Hora)
            .ToListAsync();
    }

    public async Task<(Cita? Cita, string? Error, string? TokenCancelacion)> ReservarAsync(DateOnly fecha, TimeOnly hora, int tramiteId, string nombre, string? email, int? usuarioId)
    {
        email = string.IsNullOrWhiteSpace(email)
            ? null
            : email.Trim().ToLowerInvariant();
        if (email is not null && !ValidacionHelper.EmailValido(email))
        {
            return (null, "El correo no es válido.", null);
        }

        if (usuarioId is null && email is null)
        {
            return (null, "Indica un correo para recibir el enlace de cancelación.", null);
        }

        var hoy = RelojMadrid.Hoy;
        if (fecha < hoy)
        {
            return (null, "No se puede reservar en una fecha pasada.", null);
        }

        if (fecha == hoy && hora <= RelojMadrid.Hora)
        {
            return (null, "Esa hora ya ha pasado.", null);
        }

        var tramite = await _db.Tramites
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tramiteId && t.Activo);
        if (tramite is null)
        {
            return (null, "El trámite no existe.", null);
        }

        var fin = hora.AddMinutes(tramite.DuracionMinutos);
        if (fin <= hora)
        {
            return (null, "La duración del trámite no es válida.", null);
        }

        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await _horarios.BloquearDiaAsync(fecha);
        var rangos = await _horarios.GetRangosAsync(fecha);
        if (!HorarioService.GenerarSlots(rangos).Contains(hora)
            || !HorarioService.CabeEnRangos(hora, tramite.DuracionMinutos, rangos))
        {
            return (null, "Esa hora no está disponible para este trámite.", null);
        }

        if (await _db.Citas.AnyAsync(c =>
            c.Fecha == fecha && c.Hora < fin && c.HoraFin > hora))
        {
            return (null, "Esa hora se solapa con otra cita. Elige otra.", null);
        }

        var token = usuarioId is null ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_') : null;
        var tokenHash = token is null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var cita = new Cita
        {
            UsuarioId = usuarioId,
            TramiteId = tramiteId,
            Fecha = fecha,
            Hora = hora,
            HoraFin = fin,
            Nombre = nombre.Trim(),
            Email = email?.Trim(),
            TokenCancelacionHash = tokenHash,
            TokenCancelacionExpiraUtc = token is null ? null : DateTime.UtcNow.AddDays(30)
        };
        _db.Citas.Add(cita);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return (cita, null, token);
    }

    public async Task<CancelarResultado> CancelarAnonimaAsync(int id, string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return CancelarResultado.Prohibido;
        }
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var cita = await _db.Citas.FirstOrDefaultAsync(c =>
            c.Id == id && c.UsuarioId == null && c.TokenCancelacionHash == hash);
        if (cita is null)
        {
            return CancelarResultado.Prohibido;
        }

        if (cita.TokenCancelacionExpiraUtc is null || cita.TokenCancelacionExpiraUtc <= DateTime.UtcNow)
        {
            cita.TokenCancelacionHash = null;
            cita.TokenCancelacionExpiraUtc = null;
            await _db.SaveChangesAsync();
            return CancelarResultado.Prohibido;
        }

        if (cita.Fecha < RelojMadrid.Hoy)
        {
            return CancelarResultado.Pasada;
        }

        _db.Citas.Remove(cita);
        await _db.SaveChangesAsync();
        return CancelarResultado.Ok;
    }

    public async Task<CancelarResultado> CancelarAsync(int id, int usuarioId, bool esAdmin)
    {
        var c = await _db.Citas.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null)
        {
            return CancelarResultado.NoExiste;
        }

        if (!esAdmin && c.UsuarioId != usuarioId)
        {
            return CancelarResultado.Prohibido;
        }

        if (!esAdmin && c.Fecha < RelojMadrid.Hoy)
        {
            return CancelarResultado.Pasada;
        }

        _db.Citas.Remove(c);
        await _db.SaveChangesAsync();
        return CancelarResultado.Ok;
    }
}
