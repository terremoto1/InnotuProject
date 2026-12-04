using GestionCitasData.Models;
namespace GestionCitas.Models;

public record ApiError(string Error);

public record EventoDto(int Id, string FechaUtc, string Tipo, int? UsuarioId, string? UsuarioEmail, string? Ip, string? Detalle)
{
    public static EventoDto De(RegistroEvento e) =>
        new(e.Id, DateTime.SpecifyKind(e.FechaUtc, DateTimeKind.Utc).ToString("o"), e.Tipo, e.UsuarioId, e.UsuarioEmail, e.Ip, e.Detalle);
}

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
