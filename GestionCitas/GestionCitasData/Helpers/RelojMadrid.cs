namespace GestionCitasData.Helpers;

/// <summary>Reloj de negocio: citas y calendario usan siempre la hora local peninsular.</summary>
public static class RelojMadrid
{
    private static readonly TimeZoneInfo Zona = CargarZona();

    private static TimeZoneInfo CargarZona()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time"); }
    }

    public static DateTime Ahora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);
    public static DateOnly Hoy => DateOnly.FromDateTime(Ahora);
    public static TimeOnly Hora => TimeOnly.FromDateTime(Ahora);
}
