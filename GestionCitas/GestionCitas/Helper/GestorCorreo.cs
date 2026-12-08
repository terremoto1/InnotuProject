using System.Net;
using System.Net.Mail;
using GestionCitasData.Models;
using Microsoft.Extensions.Options;

namespace GestionCitas.Helper;

public class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
    public bool EnableSsl { get; set; } = true;
}

public interface IGestorCorreo
{
    Task<bool> EnviarEnlaceCancelacionAsync(Cita cita, string token, string url);
}

public class GestorCorreo : IGestorCorreo
{
    private readonly SmtpOptions _options;
    private readonly ILogger<GestorCorreo> _logger;

    public GestorCorreo(IOptions<SmtpOptions> options, ILogger<GestorCorreo> logger)
    { _options = options.Value; _logger = logger; }

    public async Task<bool> EnviarEnlaceCancelacionAsync(Cita cita, string token, string url)
    {
        if (string.IsNullOrWhiteSpace(_options.Host) || string.IsNullOrWhiteSpace(_options.From) || string.IsNullOrWhiteSpace(cita.Email))
        {
            _logger.LogWarning("No se envió el enlace de cancelación de la cita {CitaId}: falta configuración SMTP o correo del destinatario.", cita.Id);
            return false;
        }

        try
        {
            using var message = new MailMessage(_options.From, cita.Email)
            {
                Subject = "Enlace para cancelar tu cita",
                Body = $"Hola {cita.Nombre},\n\nPuedes cancelar tu cita del {cita.Fecha:dd/MM/yyyy} a las {cita.Hora:HH:mm} desde este enlace (válido durante 30 días y de un solo uso):\n{url}\n\nSi no solicitaste esta cita, ignora este mensaje."
            };
            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };
            if (!string.IsNullOrWhiteSpace(_options.User)) client.Credentials = new NetworkCredential(_options.User, _options.Password);
            await client.SendMailAsync(message);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el enlace de cancelación para la cita {CitaId}.", cita.Id);
            return false;
        }
    }
}
