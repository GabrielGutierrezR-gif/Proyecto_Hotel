using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace Hotel_Utilitarios.Exportacion
{
    // Genera un archivo .xlsx (Office Open XML) sin librerías externas.
    // Un .xlsx es un ZIP con varios XML: aquí se arma el mínimo que Excel necesita.
    public static class ExportadorExcel
    {
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public static byte[] Generar(TablaReporte tabla)
        {
            using var memoria = new MemoryStream();
            using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
            {
                Escribir(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                    "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                    "</Types>");

                Escribir(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                    "</Relationships>");

                var nombreHoja = SecurityElement.Escape(NombreHoja(tabla.Titulo));
                Escribir(zip, "xl/workbook.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                    $"<sheets><sheet name=\"{nombreHoja}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");

                Escribir(zip, "xl/_rels/workbook.xml.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                    "</Relationships>");

                // Estilos: 0 normal, 1 negrita (encabezados/totales), 2 número con 2 decimales, 3 número negrita, 4 título grande
                Escribir(zip, "xl/styles.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                    "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                    "<fonts count=\"3\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
                    "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
                    "<font><b/><sz val=\"14\"/><name val=\"Calibri\"/></font></fonts>" +
                    "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
                    "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFDDEBF7\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
                    "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                    "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                    "<cellXfs count=\"5\">" +
                    "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                    "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +
                    "<xf numFmtId=\"4\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
                    "<xf numFmtId=\"4\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\"/>" +
                    "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
                    "</cellXfs><cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>");

                Escribir(zip, "xl/worksheets/sheet1.xml", Hoja(tabla));
            }
            return memoria.ToArray();
        }

        private static string Hoja(TablaReporte tabla)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");

            // Ancho de columnas según el texto más largo
            sb.Append("<cols>");
            for (int c = 0; c < tabla.Columnas.Count; c++)
            {
                var largo = Math.Max(tabla.Columnas[c].Length,
                    tabla.Filas.Select(f => c < f.Length ? TablaReporte.Texto(f[c]).Length : 0).DefaultIfEmpty(0).Max());
                sb.Append($"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{Math.Clamp(largo + 3, 8, 60)}\" customWidth=\"1\"/>");
            }
            sb.Append("</cols><sheetData>");

            var fila = 1;
            sb.Append($"<row r=\"{fila}\">{CeldaTexto(0, fila, tabla.Titulo, 4)}</row>");
            fila++;
            if (!string.IsNullOrWhiteSpace(tabla.Subtitulo))
            {
                sb.Append($"<row r=\"{fila}\">{CeldaTexto(0, fila, tabla.Subtitulo!, 0)}</row>");
                fila++;
            }
            fila++; // fila en blanco

            sb.Append($"<row r=\"{fila}\">");
            for (int c = 0; c < tabla.Columnas.Count; c++)
                sb.Append(CeldaTexto(c, fila, tabla.Columnas[c], 1));
            sb.Append("</row>");
            fila++;

            foreach (var datos in tabla.Filas)
            {
                sb.Append(Fila(datos, fila, negrita: false));
                fila++;
            }

            if (tabla.Totales != null)
                sb.Append(Fila(tabla.Totales, fila, negrita: true));

            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        private static string Fila(object?[] datos, int fila, bool negrita)
        {
            var sb = new StringBuilder($"<row r=\"{fila}\">");
            for (int c = 0; c < datos.Length; c++)
            {
                var v = datos[c];
                var referencia = Columna(c) + fila;
                if (v is int or long or decimal or double)
                {
                    var numero = Convert.ToDecimal(v, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                    var estilo = v is int or long ? (negrita ? 1 : 0) : (negrita ? 3 : 2);
                    sb.Append($"<c r=\"{referencia}\" s=\"{estilo}\"><v>{numero}</v></c>");
                }
                else
                {
                    sb.Append(CeldaTexto(c, fila, TablaReporte.Texto(v), negrita ? 1 : 0));
                }
            }
            return sb.Append("</row>").ToString();
        }

        private static string CeldaTexto(int columna, int fila, string texto, int estilo) =>
            $"<c r=\"{Columna(columna)}{fila}\" t=\"inlineStr\" s=\"{estilo}\"><is><t xml:space=\"preserve\">{SecurityElement.Escape(texto)}</t></is></c>";

        // 0 -> A, 25 -> Z, 26 -> AA
        private static string Columna(int indice)
        {
            var nombre = string.Empty;
            indice++;
            while (indice > 0)
            {
                var resto = (indice - 1) % 26;
                nombre = (char)('A' + resto) + nombre;
                indice = (indice - 1) / 26;
            }
            return nombre;
        }

        // Excel no permite estos caracteres en el nombre de la hoja y máximo 31 letras
        private static string NombreHoja(string titulo)
        {
            var limpio = new string(titulo.Where(ch => !"[]:*?/\\".Contains(ch)).ToArray()).Trim();
            if (limpio.Length == 0) limpio = "Reporte";
            return limpio.Length > 31 ? limpio[..31] : limpio;
        }

        private static void Escribir(ZipArchive zip, string ruta, string contenido)
        {
            var entrada = zip.CreateEntry(ruta, CompressionLevel.Fastest);
            using var escritor = new StreamWriter(entrada.Open(), new UTF8Encoding(false));
            escritor.Write(contenido);
        }
    }
}
