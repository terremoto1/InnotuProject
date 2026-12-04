using System.ComponentModel.DataAnnotations;
namespace GestionCitasData.Models;

public class Tramite
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string Nombre { get; set; } = "";
    [MaxLength(300)] public string Descripcion { get; set; } = "";
    public int DuracionMinutos { get; set; } = 15;
    public bool Activo { get; set; } = true;
}
