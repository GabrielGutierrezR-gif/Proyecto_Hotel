namespace Hotel_Utilitarios
{
    // Configuración del correo (sección "Smtp" en appsettings.json o user-secrets)
    public class SmtpOpciones
    {
        public bool Habilitado { get; set; } = false;
        public string Host { get; set; } = "smtp.gmail.com";
        public int Puerto { get; set; } = 587;
        public bool UsarSsl { get; set; } = true;
        public string Usuario { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Remitente { get; set; } = string.Empty;
        public string NombreRemitente { get; set; } = "Hotel";
    }
}
