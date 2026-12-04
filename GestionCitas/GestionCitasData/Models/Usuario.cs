using System.ComponentModel.DataAnnotations;
namespace GestionCitasData.Models;

public class Usuario
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string Nombre { get; set; } = "";
    [Required, MaxLength(150)] public string Email { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";
    [Required, MaxLength(30)] public string Rol { get; set; } = "Admin";
}
