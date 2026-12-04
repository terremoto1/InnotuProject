using System.ComponentModel.DataAnnotations;
namespace GestionCitasData.Models;

/// <summary>Registro de auditoría: quién hizo qué, cuándo y desde dónde.</summary>
public class RegistroEvento
{
    public int Id { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
    [Required, MaxLength(40)] public string Tipo { get; set; } = "";
    public int? UsuarioId { get; set; }
    [MaxLength(150)] public string? UsuarioEmail { get; set; }
    [MaxLength(45)] public string? Ip { get; set; }
    [MaxLength(400)] public string? Detalle { get; set; }
}
