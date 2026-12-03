using System.Globalization;
using System.Text;

namespace Hotel_Utilitarios.Exportacion
{
    // Genera un PDF sencillo (tabla en hoja horizontal, varias páginas) sin librerías externas.
    // Usa la fuente Helvetica que traen todos los visores de PDF, con codificación WinAnsi (acentos y ñ).
    public static class ExportadorPdf
    {
        public const string ContentType = "application/pdf";

        private const float AnchoPagina = 842f;   // A4 horizontal
        private const float AltoPagina = 595f;
        private const float Margen = 36f;
        private const float TamanoFuente = 9f;
        private const float AltoFila = 15f;

        public static byte[] Generar(TablaReporte tabla)
        {
            var columnas = tabla.Columnas.Count == 0 ? 1 : tabla.Columnas.Count;
            var textos = tabla.Filas.Select(f => Enumerable.Range(0, columnas).Select(c => c < f.Length ? TablaReporte.Texto(f[c]) : "").ToArray()).ToList();
            var totales = tabla.Totales?.Select(TablaReporte.Texto).ToArray();
            var numericas = Enumerable.Range(0, columnas)
                .Select(c => tabla.Filas.Count > 0 && tabla.Filas.All(f => c < f.Length && (f[c] is null or int or long or decimal or double)))
                .ToArray();

            // Ancho de cada columna proporcional al texto más largo
            var largos = Enumerable.Range(0, columnas).Select(c =>
                Math.Max(c < tabla.Columnas.Count ? tabla.Columnas[c].Length : 4,
                         textos.Select(t => t[c].Length).DefaultIfEmpty(0).Max())).Select(l => (float)Math.Clamp(l, 4, 45)).ToArray();
            var disponible = AnchoPagina - 2 * Margen;
            var anchos = largos.Select(l => l / largos.Sum() * disponible).ToArray();

            // Paginación
            var filasPorPagina = (int)((AltoPagina - 2 * Margen - 70) / AltoFila);
            var paginas = new List<List<string[]>>();
            for (int i = 0; i < Math.Max(textos.Count, 1); i += filasPorPagina)
                paginas.Add(textos.Skip(i).Take(filasPorPagina).ToList());

            var contenidos = new List<string>();
            for (int p = 0; p < paginas.Count; p++)
            {
                var esUltima = p == paginas.Count - 1;
                contenidos.Add(ContenidoPagina(tabla, paginas[p], anchos, numericas, esUltima ? totales : null, p + 1, paginas.Count));
            }

            return ArmarPdf(contenidos);
        }

        private static string ContenidoPagina(TablaReporte tabla, List<string[]> filas, float[] anchos, bool[] numericas,
            string[]? totales, int pagina, int totalPaginas)
        {
            var sb = new StringBuilder();
            var y = AltoPagina - Margen;

            Texto(sb, Margen, y - 14, 15, true, tabla.Titulo);
            y -= 22;
            if (!string.IsNullOrWhiteSpace(tabla.Subtitulo))
            {
                Texto(sb, Margen, y - 10, 10, false, tabla.Subtitulo!);
                y -= 16;
            }
            y -= 12;

            // Encabezado con fondo azul claro
            sb.Append(F($"0.867 0.922 0.969 rg {Margen} {y - AltoFila + 4} {AnchoPagina - 2 * Margen} {AltoFila} re f 0 0 0 rg\n"));
            FilaTexto(sb, tabla.Columnas.ToArray(), anchos, numericas, y, true, encabezado: true);
            y -= AltoFila;

            foreach (var fila in filas)
            {
                FilaTexto(sb, fila, anchos, numericas, y, false, encabezado: false);
                y -= AltoFila;
            }

            if (totales != null)
            {
                sb.Append(F($"0.5 w {Margen} {y + AltoFila - 11} m {AnchoPagina - Margen} {y + AltoFila - 11} l S\n"));
                FilaTexto(sb, totales, anchos, numericas, y, true, encabezado: false);
            }

            var pie = $"Página {pagina} de {totalPaginas}  -  Generado el {DateTime.Now:dd/MM/yyyy HH:mm}";
            Texto(sb, Margen, Margen - 14, 8, false, pie);
            return sb.ToString();
        }

        private static void FilaTexto(StringBuilder sb, string[] celdas, float[] anchos, bool[] numericas, float y, bool negrita, bool encabezado)
        {
            var x = Margen;
            for (int c = 0; c < anchos.Length; c++)
            {
                var texto = c < celdas.Length ? celdas[c] : "";
                var maxCaracteres = (int)(anchos[c] / (TamanoFuente * 0.52f));
                if (texto.Length > maxCaracteres && maxCaracteres > 3)
                    texto = texto[..(maxCaracteres - 2)] + "..";

                var alinearDerecha = numericas[c] && !encabezado;
                var xTexto = alinearDerecha
                    ? x + anchos[c] - 4 - texto.Length * TamanoFuente * 0.5f
                    : x + 3;

                Texto(sb, xTexto, y - 10, TamanoFuente, negrita, texto);
                x += anchos[c];
            }
        }

        private static void Texto(StringBuilder sb, float x, float y, float tamano, bool negrita, string texto)
        {
            sb.Append(F($"BT /{(negrita ? "F2" : "F1")} {tamano} Tf {x} {y} Td ({Escapar(texto)}) Tj ET\n"));
        }

        // Números siempre con punto decimal (el PDF no acepta coma)
        private static string F(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

        private static string Escapar(string texto)
        {
            var sb = new StringBuilder();
            foreach (var ch in texto)
            {
                if (ch == '\\' || ch == '(' || ch == ')') sb.Append('\\').Append(ch);
                else if (ch < 32) sb.Append(' ');
                else if (ch > 255) sb.Append('?');   // fuera de WinAnsi
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        private static byte[] ArmarPdf(List<string> contenidos)
        {
            // Objetos: 1 Catálogo, 2 Páginas, 3 Helvetica, 4 Helvetica-Bold, luego (Página, Contenido) por cada hoja
            var objetos = new List<byte[]>();
            var latin1 = Encoding.Latin1;

            var idsPaginas = Enumerable.Range(0, contenidos.Count).Select(i => 5 + i * 2).ToList();
            objetos.Add(latin1.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
            objetos.Add(latin1.GetBytes($"<< /Type /Pages /Kids [{string.Join(" ", idsPaginas.Select(id => $"{id} 0 R"))}] /Count {contenidos.Count} >>"));
            objetos.Add(latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
            objetos.Add(latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));

            for (int i = 0; i < contenidos.Count; i++)
            {
                var idContenido = idsPaginas[i] + 1;
                objetos.Add(latin1.GetBytes(
                    $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {AnchoPagina} {AltoPagina}] " +
                    $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {idContenido} 0 R >>"));

                var flujo = latin1.GetBytes(contenidos[i]);
                var cabecera = latin1.GetBytes($"<< /Length {flujo.Length} >>\nstream\n");
                var pie = latin1.GetBytes("\nendstream");
                objetos.Add(cabecera.Concat(flujo).Concat(pie).ToArray());
            }

            using var ms = new MemoryStream();
            void W(string s) { var b = latin1.GetBytes(s); ms.Write(b, 0, b.Length); }

            W("%PDF-1.4\n%âãÏÓ\n");
            var posiciones = new List<long>();
            for (int i = 0; i < objetos.Count; i++)
            {
                posiciones.Add(ms.Position);
                W($"{i + 1} 0 obj\n");
                ms.Write(objetos[i], 0, objetos[i].Length);
                W("\nendobj\n");
            }

            var inicioXref = ms.Position;
            W($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n");
            foreach (var pos in posiciones)
                W($"{pos:D10} 00000 n \n");
            W($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{inicioXref}\n%%EOF\n");

            return ms.ToArray();
        }
    }
}
