using GestionCitasData.Context;
using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionCitasData.Services;

public class TramiteService
{
    private readonly CitasDbContext _db;
    public TramiteService(CitasDbContext db)
    {
        _db = db;
    }

    public Task<List<Tramite>> ListarAsync(bool todos = false) =>
        _db.Tramites.AsNoTracking().Where(t => todos || t.Activo).OrderBy(t => t.Nombre).ToListAsync();

    public Task<Tramite?> ObtenerAsync(int id) => _db.Tramites.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);

    private static string? Validar(Tramite t)
    {
        t.Nombre = t.Nombre.Trim();
        t.Descripcion = (t.Descripcion ?? "").Trim();
        if (t.Nombre.Length < 2 || t.Nombre.Length > 120) return "El nombre debe tener entre 2 y 120 caracteres.";
        if (t.Descripcion.Length > 300) return "La descripción no puede superar los 300 caracteres.";
        if (t.DuracionMinutos < 5 || t.DuracionMinutos > 240) return "La duración debe estar entre 5 y 240 minutos.";
        return null;
    }

    public async Task<(Tramite? Tramite, string? Error)> CrearAsync(Tramite t)
    {
        var error = Validar(t);
        if (error is not null) return (null, error);
        t.Id = 0;
        _db.Tramites.Add(t);
        await _db.SaveChangesAsync();
        return (t, null);
    }

    /// <summary>Devuelve (null, null) si el trámite no existe.</summary>
    public async Task<(Tramite? Tramite, string? Error)> ActualizarAsync(int id, Tramite datos)
    {
        var error = Validar(datos);
        if (error is not null) return (null, error);
        var t = await _db.Tramites.FindAsync(id);
        if (t is null) return (null, null);
        t.Nombre = datos.Nombre;
        t.Descripcion = datos.Descripcion;
        t.DuracionMinutos = datos.DuracionMinutos;
        t.Activo = datos.Activo;
        await _db.SaveChangesAsync();
        return (t, null);
    }

    /// <summary>Si el trámite ya tiene citas se desactiva en lugar de borrarse.</summary>
    public async Task<bool> EliminarAsync(int id)
    {
        var t = await _db.Tramites.FindAsync(id);
        if (t is null) return false;
        if (await _db.Citas.AnyAsync(c => c.TramiteId == id)) t.Activo = false; else _db.Tramites.Remove(t);
        await _db.SaveChangesAsync();
        return true;
    }
}
