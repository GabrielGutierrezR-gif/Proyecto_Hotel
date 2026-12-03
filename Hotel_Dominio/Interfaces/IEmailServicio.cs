namespace Hotel_Dominio.Interfaces
{
    public interface IEmailServicio
    {
        // Devuelve true si se envió. Nunca lanza excepción: un correo fallido no debe deshacer una reservación o un pago.
        Task<bool> EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default);
    }
}
