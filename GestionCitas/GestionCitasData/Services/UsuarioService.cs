using GestionCitasData.Context;
using GestionCitasData.Helpers;
using GestionCitasData.Models;
using Microsoft.EntityFrameworkCore;

namespace GestionCitasData.Services;

public class UsuarioService
{
    private readonly CitasDbContext _db;
    public UsuarioService(CitasDbContext db)
    {
        _db = db;
    }

    private static string Norm(string? email) => (email ?? "").Trim().ToLowerInvariant();

    // Se verifica contra este hash cuando el correo no existe, para que el login tarde lo mismo en ambos casos.
    private static readonly string HashFicticio = PasswordHelper.Hash("contraseña-ficticia-para-igualar-tiempos");

    public async Task<Usuario?> AutenticarAsync(string? email, string? password)
    {
        var u = await _db.Usuarios.FirstOrDefaultAsync(x => x.Email == Norm(email));
        if (u is null)
        {
            PasswordHelper.Verify(password ?? "", HashFicticio);
            return null;
        }

        return PasswordHelper.Verify(password ?? "", u.PasswordHash) ? u : null;
    }

    /// <summary>
    /// Error != null: datos no válidos. Nuevo != null: cuenta creada.
    /// Nuevo == null y Error == null: el correo ya existía (no se revela al usuario para evitar enumerar cuentas).
    /// </summary>
    public async Task<(Usuario? Nuevo, string? Error)> RegistrarAsync(string? nombre, string? email, string? password, string? confirmar)
    {
        nombre = (nombre ?? "").Trim();
        var mail = Norm(email);
        if (nombre.Length < 2 || nombre.Length > 120) return (null, "Escribe tu nombre completo.");
        if (!ValidacionHelper.EmailValido(mail)) return (null, "El correo no es válido.");
        if ((password ?? "").Length < 8) return (null, "La contraseña debe tener al menos 8 caracteres.");
        if (password != confirmar) return (null, "Las contraseñas no coinciden.");

        var hash = PasswordHelper.Hash(password!);   // se calcula siempre: mismo tiempo exista o no el correo
        if (await _db.Usuarios.AnyAsync(x => x.Email == mail)) return (null, null);

        var u = new Usuario { Nombre = nombre, Email = mail, PasswordHash = hash, Rol = "Usuario" };
        _db.Usuarios.Add(u);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (null, null); // alta simultánea con el mismo correo
        }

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
