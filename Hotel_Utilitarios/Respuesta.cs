using System.Text.Json.Serialization;

namespace Hotel_Utilitarios
{
    // Indica qué código HTTP corresponde a un error (no se envía en el JSON)
    public enum TipoError
    {
        Ninguno = 0,
        Validacion = 400,
        NoAutenticado = 401,
        Prohibido = 403,
        NoEncontrado = 404,
        Conflicto = 409
    }

    public class Respuesta<T>
    {
        public bool Exito { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public T? Datos { get; set; }
        public List<string> Errores { get; set; } = new();

        [JsonIgnore]
        public TipoError TipoError { get; set; } = TipoError.Ninguno;

        public static Respuesta<T> Ok(T datos, string mensaje = "Operación exitosa.")
        {
            return new Respuesta<T>
            {
                Exito = true,
                Mensaje = mensaje,
                Datos = datos
            };
        }

        // 400 - datos inválidos o regla de negocio no cumplida
        public static Respuesta<T> Error(string mensaje, List<string>? errores = null)
        {
            return new Respuesta<T>
            {
                Exito = false,
                Mensaje = mensaje,
                Errores = errores ?? new List<string>(),
                TipoError = TipoError.Validacion
            };
        }

        // 404 - el recurso no existe (o no le pertenece al usuario)
        public static Respuesta<T> NoEncontrado(string mensaje) =>
            new() { Exito = false, Mensaje = mensaje, TipoError = TipoError.NoEncontrado };

        // 409 - conflicto: otra persona modificó el registro, habitación ya reservada, etc.
        public static Respuesta<T> Conflicto(string mensaje, List<string>? errores = null) =>
            new() { Exito = false, Mensaje = mensaje, Errores = errores ?? new List<string>(), TipoError = TipoError.Conflicto };

        // 403 - autenticado pero sin permiso sobre este recurso
        public static Respuesta<T> Prohibido(string mensaje) =>
            new() { Exito = false, Mensaje = mensaje, TipoError = TipoError.Prohibido };
    }
}
