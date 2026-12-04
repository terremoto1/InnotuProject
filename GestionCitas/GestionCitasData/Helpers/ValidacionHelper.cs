using System.Net.Mail;
namespace GestionCitasData.Helpers;

public static class ValidacionHelper
{
    /// <summary>Correo con formato válido, sin espacios, sin nombre visible (&quot;Ana &lt;a@b.es&gt;&quot;) y dominio con punto.</summary>
    public static bool EmailValido(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 150 || email.Any(char.IsWhiteSpace)) return false;
        return MailAddress.TryCreate(email, out var a)
            && string.Equals(a.Address, email, StringComparison.OrdinalIgnoreCase)
            && a.Host.Contains('.');
    }
}
