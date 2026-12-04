using System.Net.Mail;
using GestionCitasData.Context;
using GestionCitasData.Helpers;
using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;
namespace GestionCitasData.Services;

public class UsuarioService
{
    private readonly CitasDbContext _db;
    public UsuarioService(CitasDbContext db) => _db = db;

    private static string Norm(string? email) => (email ?? "").Trim().ToLowerInvariant();

    public async Task<Usuario?> AutenticarAsync(string? email, string? password)
    {
        var u = await _db.Usuarios.FirstOrDefaultAsync(x => x.Email == Norm(email));
        return u is not null && PasswordHelper.Verify(password ?? "", u.PasswordHash) ? u : null;
    }

    public async Task<(Usuario? Usuario, string? Error)> RegistrarAsync(string? nombre, string? email, string? password, string? confirmar)
    {
        nombre = (nombre ?? "").Trim(); var mail = Norm(email);
        if (nombre.Length < 2 || nombre.Length > 120) return (null, "Escribe tu nombre completo.");
        if (mail.Length > 150 || !MailAddress.TryCreate(mail, out _)) return (null, "El correo no es válido.");
        if ((password ?? "").Length < 8) return (null, "La contraseña debe tener al menos 8 caracteres.");
        if (password != confirmar) return (null, "Las contraseñas no coinciden.");
        if (await _db.Usuarios.AnyAsync(x => x.Email == mail)) return (null, "Ya existe una cuenta con ese correo.");

        var u = new Usuario { Nombre = nombre, Email = mail, PasswordHash = PasswordHelper.Hash(password!), Rol = "Usuario" };
        _db.Usuarios.Add(u);
        await _db.SaveChangesAsync();
        return (u, null);
    }

    /// <summary>Crea el administrador inicial si todavía no hay usuarios.</summary>
    public async Task AsegurarAdminAsync(string nombre, string email, string password)
    {
        if (await _db.Usuarios.AnyAsync()) return;
        _db.Usuarios.Add(new Usuario { Nombre = nombre, Email = Norm(email), PasswordHash = PasswordHelper.Hash(password), Rol = "Admin" });
        await _db.SaveChangesAsync();
    }
}
