using System.Net;
using System.Net.Mail;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.Extensions.Logging;

namespace Hotel_AccesoDatos.Servicios
{
    // Envío de correos por SMTP (System.Net.Mail, no necesita paquetes extra).
    // Con Gmail: activar verificación en 2 pasos y usar una "contraseña de aplicación".
    public class SmtpEmailServicio : IEmailServicio
    {
        private readonly SmtpOpciones _opciones;
        private readonly ILogger<SmtpEmailServicio> _logger;

        public SmtpEmailServicio(SmtpOpciones opciones, ILogger<SmtpEmailServicio> logger)
        {
            _opciones = opciones;
            _logger = logger;
        }

        public async Task<bool> EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default)
        {
            if (!_opciones.Habilitado)
            {
                _logger.LogInformation("Correo NO enviado (Smtp:Habilitado = false). Para: {Destinatario} | Asunto: {Asunto}", destinatario, asunto);
                return false;
            }

            try
            {
                using var mensaje = new MailMessage
                {
                    From = new MailAddress(_opciones.Remitente, _opciones.NombreRemitente),
                    Subject = asunto,
                    Body = cuerpoHtml,
                    IsBodyHtml = true
                };
                mensaje.To.Add(destinatario);

                using var smtp = new SmtpClient(_opciones.Host, _opciones.Puerto)
                {
                    EnableSsl = _opciones.UsarSsl,
                    Credentials = new NetworkCredential(_opciones.Usuario, _opciones.Password)
                };

                await smtp.SendMailAsync(mensaje, ct);
                _logger.LogInformation("Correo enviado. Para: {Destinatario} | Asunto: {Asunto}", destinatario, asunto);
                return true;
            }
            catch (Exception ex)
            {
                // No se registra la contraseña ni el contenido del correo
                _logger.LogWarning(ex, "No se pudo enviar el correo a {Destinatario} | Asunto: {Asunto}", destinatario, asunto);
                return false;
            }
        }
    }
}
