namespace Hotel_Utilitarios.Exportacion
{
    // Datos de un reporte en forma de tabla, listos para exportar a Excel o PDF
    public class TablaReporte
    {
        public string Titulo { get; set; } = string.Empty;
        public string? Subtitulo { get; set; }
        public List<string> Columnas { get; set; } = new();

        // Cada fila tiene un valor por columna. Los números (int, decimal) se exportan como números.
        public List<object?[]> Filas { get; set; } = new();

        // Fila final opcional con totales (se muestra en negrita)
        public object?[]? Totales { get; set; }

        public static string Texto(object? valor) => valor switch
        {
            null => string.Empty,
            decimal d => d.ToString("N2", System.Globalization.CultureInfo.InvariantCulture),
            double d => d.ToString("N2", System.Globalization.CultureInfo.InvariantCulture),
            DateOnly f => f.ToString("dd/MM/yyyy"),
            DateTime f => f.ToString("dd/MM/yyyy HH:mm"),
            bool b => b ? "Sí" : "No",
            _ => valor.ToString() ?? string.Empty
        };
    }
}
