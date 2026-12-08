using System.ComponentModel.DataAnnotations;
namespace GestionCitasData.Models;

public class Cita
{
    public int Id { get; set; }
    public int TramiteId { get; set; }
    public Tramite? Tramite { get; set; }
    /// <summary>Usuario registrado que reservó (null si reservó sin cuenta).</summary>
    public int? UsuarioId { get; set; }
    public DateOnly Fecha { get; set; }
    public TimeOnly Hora { get; set; }
    /// <summary>Hora + duración del trámite en el momento de reservar. Sirve para detectar solapes.</summary>
    public TimeOnly HoraFin { get; set; }
    [Required, MaxLength(150)] public string Nombre { get; set; } = "";
    [MaxLength(150)] public string? Email { get; set; }
    /// <summary>Hash del token revocable para cancelar reservas sin cuenta.</summary>
    [MaxLength(64)] public string? TokenCancelacionHash { get; set; }
    public DateTime? TokenCancelacionExpiraUtc { get; set; }
    public DateTime CreadaEn { get; set; } = DateTime.UtcNow;
}
