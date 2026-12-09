using System.Text.Json.Serialization;

namespace GestionCitasClient;

// DTOs equivalentes a los de GestionCitas/Models/ApiModels.cs y HorarioService.cs.

/// <summary>Cuerpo de error del servidor: { "error": "..." }.</summary>
public record ApiError([property: JsonPropertyName("error")] string? Error);

// Trámites
public record TramiteRequest(string? Nombre, string? Descripcion, int DuracionMinutos = 15, bool Activo = true);
public record TramiteDto(int Id, string Nombre, string Descripcion, int DuracionMinutos, bool Activo);

// Horarios: From/To en "HH:mm"; Step = minutos de cada franja (por defecto 15).
public record RangoDto(string From, string To, int Step = 15);

// Citas
public record SlotDto(string Hora, bool Libre);
public record ReservaRequest(string? Fecha, string? Hora, string? Nombre, int TramiteId, string? Email);
public record ReservaResponse(int Id);
public record CitaDto(int Id, string Fecha, string Hora, string HoraFin, int TramiteId, string Tramite, string Nombre, string? Email);

// Eventos (admin)
public record EventoDto(int Id, string FechaUtc, string Tipo, int? UsuarioId, string? UsuarioEmail, string? Ip, string? Detalle);
