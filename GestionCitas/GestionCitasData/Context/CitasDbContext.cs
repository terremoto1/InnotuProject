using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;
namespace GestionCitasData.Context;

public class CitasDbContext : DbContext
{
    public CitasDbContext(DbContextOptions<CitasDbContext> options) : base(options) { }

    public DbSet<Tramite> Tramites => Set<Tramite>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<ConfiguracionHorario> Configuracion => Set<ConfiguracionHorario>();
    public DbSet<HorarioDia> HorariosDia => Set<HorarioDia>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<RegistroEvento> RegistrosEvento => Set<RegistroEvento>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Evita que dos personas reserven la misma hora.
        b.Entity<Cita>().HasIndex(c => new { c.Fecha, c.Hora }).IsUnique();
        b.Entity<Cita>().HasIndex(c => c.UsuarioId);
        b.Entity<Cita>().HasIndex(c => c.TokenCancelacionHash).IsUnique();
        b.Entity<HorarioDia>().HasIndex(h => h.Fecha);
        b.Entity<Usuario>().HasIndex(u => u.Email).IsUnique();
        b.Entity<RegistroEvento>().HasIndex(e => e.FechaUtc);
        b.Entity<RegistroEvento>().HasIndex(e => e.Tipo);

        b.Entity<Tramite>().HasData(
            new Tramite { Id = 1, Nombre = "Empadronamiento", Descripcion = "Alta o cambio de domicilio en el padrón.", DuracionMinutos = 15 },
            new Tramite { Id = 2, Nombre = "Licencia de obra menor", Descripcion = "Reformas sin afectar a la estructura.", DuracionMinutos = 30 },
            new Tramite { Id = 3, Nombre = "Certificado de residencia", Descripcion = "Documento oficial acreditativo.", DuracionMinutos = 15 },
            new Tramite { Id = 4, Nombre = "Atención a empresas", Descripcion = "Altas, tasas y actividad económica.", DuracionMinutos = 45 });
        b.Entity<ConfiguracionHorario>().HasData(
            new ConfiguracionHorario { Id = 1, HoraInicio = new TimeOnly(9, 0), HoraFin = new TimeOnly(14, 0), DuracionSlotMinutos = 15, DiasLaborables = "1,2,3,4,5" });
    }
}
