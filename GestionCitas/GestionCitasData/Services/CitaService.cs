using GestionCitasData.Context;
using GestionCitasData.Helpers;
using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;
namespace GestionCitasData.Services;

public record SlotDto(string Hora, bool Libre);

public enum CancelarResultado { Ok, NoExiste, Prohibido, Pasada }

public class CitaService
{
    private readonly CitasDbContext _db;
    private readonly HorarioService _horarios;
    public CitaService(CitasDbContext db, HorarioService horarios) { _db = db; _horarios = horarios; }

    /// <summary>Todas las horas de inicio del día; Libre=false si la cita (con la duración del trámite) no cabe o choca con otra.</summary>
    public async Task<List<SlotDto>?> DisponiblesAsync(DateOnly fecha, int tramiteId)
    {
        var t = await _db.Tramites.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tramiteId && x.Activo);
        if (t is null) return null;
        var rangos = await _horarios.GetRangosAsync(fecha);
        var citas = await _db.Citas.AsNoTracking().Where(c => c.Fecha == fecha).Select(c => new { c.Hora, c.HoraFin }).ToListAsync();
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var ahora = TimeOnly.FromDateTime(DateTime.Now);

        return HorarioService.GenerarSlots(rangos).Select(h =>
        {
            var fin = h.AddMinutes(t.DuracionMinutos);
            var libre = fecha >= hoy && !(fecha == hoy && h <= ahora)
                        && HorarioService.CabeEnRangos(h, t.DuracionMinutos, rangos)
                        && !citas.Any(c => c.Hora < fin && c.HoraFin > h);
            return new SlotDto(h.ToString("HH:mm"), libre);
        }).ToList();
    }

    public async Task<List<Cita>> ListarAsync(DateOnly? fecha = null, int? usuarioId = null)
    {
        var q = _db.Citas.AsNoTracking().Include(c => c.Tramite).AsQueryable();
        if (fecha.HasValue) q = q.Where(c => c.Fecha == fecha.Value);
        if (usuarioId.HasValue) q = q.Where(c => c.UsuarioId == usuarioId.Value);
        return await q.OrderBy(c => c.Fecha).ThenBy(c => c.Hora).ToListAsync();
    }

    public async Task<(Cita? Cita, string? Error)> ReservarAsync(DateOnly fecha, TimeOnly hora, int tramiteId, string nombre, string? email, int? usuarioId)
    {
        email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        if (email is not null && !ValidacionHelper.EmailValido(email)) return (null, "El correo no es válido.");

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (fecha < hoy) return (null, "No se puede reservar en una fecha pasada.");
        if (fecha == hoy && hora <= TimeOnly.FromDateTime(DateTime.Now)) return (null, "Esa hora ya ha pasado.");
        var tramite = await _db.Tramites.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tramiteId && t.Activo);
        if (tramite is null) return (null, "El trámite no existe.");

        var rangos = await _horarios.GetRangosAsync(fecha);
        if (!HorarioService.GenerarSlots(rangos).Contains(hora) || !HorarioService.CabeEnRangos(hora, tramite.DuracionMinutos, rangos))
            return (null, "Esa hora no está disponible para este trámite.");
        var fin = hora.AddMinutes(tramite.DuracionMinutos);

        try
        {
            // Comprobar y guardar dentro de una transacción para que dos reservas simultáneas no se pisen.
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (await _db.Citas.AnyAsync(c => c.Fecha == fecha && c.Hora < fin && c.HoraFin > hora))
                return (null, "Esa hora se solapa con otra cita. Elige otra.");
            var cita = new Cita { UsuarioId = usuarioId, TramiteId = tramiteId, Fecha = fecha, Hora = hora, HoraFin = fin, Nombre = nombre.Trim(), Email = email?.Trim() };
            _db.Citas.Add(cita);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return (cita, null);
        }
        catch (Exception ex) when (ex is DbUpdateException || ex.GetType().Name == "MySqlException")
        {
            return (null, "Esa hora acaba de ser reservada. Elige otra.");
        }
    }

    public async Task<CancelarResultado> CancelarAsync(int id, int usuarioId, bool esAdmin)
    {
        var c = await _db.Citas.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return CancelarResultado.NoExiste;
        if (!esAdmin && c.UsuarioId != usuarioId) return CancelarResultado.Prohibido;
        if (!esAdmin && c.Fecha < DateOnly.FromDateTime(DateTime.Today)) return CancelarResultado.Pasada;
        _db.Citas.Remove(c);
        await _db.SaveChangesAsync();
        return CancelarResultado.Ok;
    }
}
