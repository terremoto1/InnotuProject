namespace GestionCitasData.Models;

/// <summary>Horario por defecto (una sola fila). Se aplica a los días sin HorarioDia propio.</summary>
public class ConfiguracionHorario
{
    public int Id { get; set; }
    public TimeOnly HoraInicio { get; set; } = new(9, 0);
    public TimeOnly HoraFin { get; set; } = new(14, 0);
    public int DuracionSlotMinutos { get; set; } = 15;
    /// <summary>Días laborables separados por coma (0=domingo ... 6=sábado).</summary>
    public string DiasLaborables { get; set; } = "1,2,3,4,5";
}
