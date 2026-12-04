namespace GestionCitasData.Models;

/// <summary>Franja horaria de un día concreto, editable por el administrador.</summary>
public class HorarioDia
{
    public int Id { get; set; }
    public DateOnly Fecha { get; set; }
    public TimeOnly HoraInicio { get; set; }
    public TimeOnly HoraFin { get; set; }
    public int DuracionMinutos { get; set; } = 15;
    /// <summary>true = día cerrado (sin horas disponibles).</summary>
    public bool Cerrado { get; set; }
}
