using GestionCitasData.Context;
using GestionCitasData.Helpers;
using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionCitasData.Services;

public record RangoDto(string From, string To, int Step);

public class HorarioService
{
    private readonly CitasDbContext _db;
    public HorarioService(CitasDbContext db)
    {
        _db = db;
    }

    public static bool TryParseFecha(string? s, out DateOnly fecha) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", out fecha);

    private static string Hm(TimeOnly t) => t.ToString("HH:mm");

    private static bool EsLaborable(ConfiguracionHorario c, DateOnly f) =>
        c.DiasLaborables.Split(',', StringSplitOptions.RemoveEmptyEntries).Contains(((int)f.DayOfWeek).ToString());

    public async Task<List<RangoDto>> GetRangosAsync(DateOnly fecha)
    {
        var filas = await _db.HorariosDia.AsNoTracking().Where(h => h.Fecha == fecha).OrderBy(h => h.HoraInicio).ToListAsync();
        if (filas.Count > 0)
        {
            return filas
                .Where(f => !f.Cerrado)
                .Select(f => new RangoDto(Hm(f.HoraInicio), Hm(f.HoraFin), f.DuracionMinutos))
                .ToList();
        }

        var cfg = await _db.Configuracion.AsNoTracking().FirstAsync();
        if (!EsLaborable(cfg, fecha))
        {
            return new List<RangoDto>();
        }

        return new List<RangoDto>
        {
            new(Hm(cfg.HoraInicio), Hm(cfg.HoraFin), cfg.DuracionSlotMinutos)
        };
    }

    public static List<TimeOnly> GenerarSlots(IEnumerable<RangoDto> rangos)
    {
        var res = new SortedSet<TimeOnly>();
        foreach (var r in rangos)
        {
            if (!TimeOnly.TryParse(r.From, out var ini) || !TimeOnly.TryParse(r.To, out var fin) || r.Step <= 0) continue;
            for (var t = ini; t.AddMinutes(r.Step) <= fin && t.AddMinutes(r.Step) > t; t = t.AddMinutes(r.Step)) res.Add(t);
        }
        return res.ToList();
    }

    /// <summary>true si la cita [ini, ini+dur) cabe entera dentro de alguna franja.</summary>
    public static bool CabeEnRangos(TimeOnly ini, int dur, IEnumerable<RangoDto> rangos)
    {
        var fin = ini.AddMinutes(dur);
        if (fin <= ini) return false; // pasaría de medianoche
        var ordenados = new List<(TimeOnly Inicio, TimeOnly Fin)>();
        foreach (var rango in rangos)
        {
            if (TimeOnly.TryParse(rango.From, out var inicio)
                && TimeOnly.TryParse(rango.To, out var finRango))
            {
                ordenados.Add((inicio, finRango));
            }
        }

        ordenados = ordenados.OrderBy(rango => rango.Inicio).ToList();
        var cursor = ini;
        var empezado = false;
        foreach (var franja in ordenados)
        {
            if (franja.Fin <= cursor)
            {
                continue;
            }

            if (!empezado)
            {
                if (cursor < franja.Inicio || cursor >= franja.Fin)
                {
                    continue;
                }

                empezado = true;
            }
            else if (franja.Inicio > cursor)
            {
                return false;
            }

            cursor = franja.Fin;
            if (cursor >= fin)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Devuelve un mensaje de error o null si todo va bien.</summary>
    public async Task<string?> GuardarRangosAsync(DateOnly fecha, List<RangoDto> rangos)
    {
        var nuevas = new List<HorarioDia>();
        foreach (var r in rangos)
        {
            if (!TimeOnly.TryParse(r.From, out var inicio)
                || !TimeOnly.TryParse(r.To, out var fin)
                || inicio >= fin)
            {
                return "Cada franja debe tener una hora de inicio anterior a la de fin.";
            }

            if (r.Step < 5 || r.Step > 120)
            {
                return "La duración del tramo debe estar entre 5 y 120 minutos.";
            }

            nuevas.Add(new HorarioDia
            {
                Fecha = fecha,
                HoraInicio = inicio,
                HoraFin = fin,
                DuracionMinutos = r.Step
            });
        }
        // 1) Las franjas del mismo día no pueden solaparse (sí pueden ser consecutivas).
        var orden = nuevas.OrderBy(n => n.HoraInicio).ToList();
        for (var i = 1; i < orden.Count; i++)
        {
            if (orden[i].HoraInicio < orden[i - 1].HoraFin)
            {
                return $"Las franjas {Hm(orden[i - 1].HoraInicio)}–{Hm(orden[i - 1].HoraFin)} "
                    + $"y {Hm(orden[i].HoraInicio)}–{Hm(orden[i].HoraFin)} se solapan.";
            }
        }

        if (nuevas.Count == 0) nuevas.Add(new HorarioDia { Fecha = fecha, Cerrado = true });
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        // Asegura que las reservas y cambios de horario del mismo día se serialicen en MySQL.
        await BloquearDiaAsync(fecha);
        var citas = await _db.Citas.AsNoTracking().Where(c => c.Fecha == fecha).ToListAsync();
        var fuera = citas.Count(c =>
            !nuevas.Any(n => !n.Cerrado
                && c.Hora >= n.HoraInicio
                && c.HoraFin <= n.HoraFin));
        if (fuera > 0)
        {
            return $"Hay {fuera} cita(s) reservada(s) fuera del nuevo horario. "
                + "Cancélalas antes de cambiar las franjas.";
        }

        var existentes = await _db.HorariosDia.Where(h => h.Fecha == fecha).ToListAsync();
        _db.HorariosDia.RemoveRange(existentes);
        _db.HorariosDia.AddRange(nuevas);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    internal async Task BloquearDiaAsync(DateOnly fecha)
    {
        // La fila de configuración siempre existe y sirve como cerrojo común por calendario.
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT `Id` FROM `Configuracion` WHERE `Id` = 1 FOR UPDATE");
    }

    /// <summary>Días del mes con al menos un hueco libre (yyyy-MM-dd).</summary>
    public async Task<List<string>> DiasDisponiblesAsync(int year, int month, int duracionMinutos = 1)
    {
        var ini = new DateOnly(year, month, 1);
        var fin = ini.AddMonths(1);
        var cfg = await _db.Configuracion.AsNoTracking().FirstAsync();
        var filas = (await _db.HorariosDia.AsNoTracking().Where(h => h.Fecha >= ini && h.Fecha < fin).ToListAsync())
            .GroupBy(h => h.Fecha).ToDictionary(g => g.Key, g => g.Any(x => !x.Cerrado));
        var res = new List<string>();
        for (var d = ini; d < fin; d = d.AddDays(1))
        {
            if (d < RelojMadrid.Hoy) continue;
            var rangos = await GetRangosAsync(d);
            var slots = GenerarSlots(rangos);
            var citas = await _db.Citas
                .AsNoTracking()
                .Where(c => c.Fecha == d)
                .Select(c => new { c.Hora, c.HoraFin })
                .ToListAsync();
            var hueco = slots.Any(h =>
                (d != RelojMadrid.Hoy || h > RelojMadrid.Hora)
                && CabeEnRangos(h, duracionMinutos, rangos)
                && !citas.Any(c => c.Hora <= h && c.HoraFin > h));
            var abierto = filas.TryGetValue(d, out var diaAbierto)
                ? diaAbierto
                : EsLaborable(cfg, d);

            if (hueco && abierto)
            {
                res.Add(d.ToString("yyyy-MM-dd"));
            }
        }
        return res;
    }
}
