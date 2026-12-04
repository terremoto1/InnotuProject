using GestionCitasData.Models;
namespace GestionCitas.Models;

public record ApiError(string Error);

public record TramiteRequest(string? Nombre, string? Descripcion, int DuracionMinutos = 15, bool Activo = true);
public record TramiteDto(int Id, string Nombre, string Descripcion, int DuracionMinutos, bool Activo)
{
    public static TramiteDto De(Tramite t) => new(t.Id, t.Nombre, t.Descripcion, t.DuracionMinutos, t.Activo);
}

public record ReservaRequest(string? Fecha, string? Hora, string? Nombre, int TramiteId, string? Email);
public record CitaDto(int Id, string Fecha, string Hora, string HoraFin, int TramiteId, string Tramite, string Nombre, string? Email)
{
    public static CitaDto De(Cita c) =>
        new(c.Id, c.Fecha.ToString("yyyy-MM-dd"), c.Hora.ToString("HH:mm"), c.HoraFin.ToString("HH:mm"), c.TramiteId, c.Tramite?.Nombre ?? "", c.Nombre, c.Email);
}
