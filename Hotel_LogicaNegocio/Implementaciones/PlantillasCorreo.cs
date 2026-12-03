using System.Globalization;
using System.Net;
using System.Text;
using Hotel_Dominio.DTOs;

namespace Hotel_LogicaNegocio.Implementaciones
{
    // Cuerpos HTML de los correos que se envían al cliente
    public static class PlantillasCorreo
    {
        private static readonly CultureInfo Cultura = new("es-CR");

        private static string M(decimal monto) => monto.ToString("N2", Cultura);
        private static string E(string? texto) => WebUtility.HtmlEncode(texto ?? string.Empty);

        private static string Envolver(string titulo, string contenido) => $@"
<div style=""font-family:Segoe UI,Arial,sans-serif;max-width:620px;margin:auto;color:#222"">
  <h2 style=""color:#1f4e79;margin-bottom:4px"">{E(titulo)}</h2>
  {contenido}
  <p style=""color:#888;font-size:12px;margin-top:24px"">Este es un correo automático, por favor no respondas a este mensaje.</p>
</div>";

        public static string ReservacionCreada(ReservacionDetalleDto r)
        {
            var filas = new StringBuilder();
            foreach (var h in r.DetalleHabitaciones)
            {
                filas.Append($@"<tr><td style=""padding:4px 8px"">Habitación {E(h.Numero)} - {E(h.TipoHabitacion)}</td>
<td style=""padding:4px 8px;text-align:right"">{M(h.TarifaFinalNoche)} / noche</td></tr>");
            }

            var contenido = $@"
<p>Hola <b>{E(r.Cliente)}</b>, recibimos tu reservación.</p>
<p><b>Código:</b> {E(r.Codigo)}<br>
<b>Entrada:</b> {r.FechaInicio:dd/MM/yyyy} &nbsp; <b>Salida:</b> {r.FechaFin:dd/MM/yyyy}<br>
<b>Huéspedes:</b> {r.CantidadAdultos} adulto(s), {r.CantidadNinos} niño(s)</p>
<table style=""border-collapse:collapse;width:100%;background:#f5f8fb"">{filas}</table>
<p>Subtotal: {M(r.Subtotal)}<br>Descuento: -{M(r.MontoDescuento)}<br>{E(r.Impuesto)}: {M(r.MontoImpuestos)}<br>
<b>Total: {M(r.Total)}</b></p>
<p style=""background:#fff4ce;padding:8px"">Estado: <b>{E(r.Estado)}</b>. Para confirmarla debes pagar un anticipo de <b>{M(r.AnticipoRequerido)}</b>.</p>";

            return Envolver("Reservación recibida", contenido);
        }

        public static string FacturaEmitida(FacturaDto f)
        {
            var filas = new StringBuilder();
            foreach (var d in f.Detalle)
            {
                filas.Append($@"<tr><td style=""padding:4px 8px"">{E(d.Concepto)}</td>
<td style=""padding:4px 8px;text-align:center"">{d.Cantidad}</td>
<td style=""padding:4px 8px;text-align:right"">{M(d.PrecioUnitario)}</td>
<td style=""padding:4px 8px;text-align:right"">{M(d.TotalLinea)}</td></tr>");
            }

            var contenido = $@"
<p>Hola <b>{E(f.Cliente)}</b>, gracias por hospedarte con nosotros. Tu cuenta quedó <b>cancelada en su totalidad</b>.</p>
<p><b>Factura:</b> {E(f.NumeroFactura)}<br><b>Reservación:</b> {E(f.CodigoReservacion)}<br>
<b>Fecha:</b> {f.FechaEmisionUtc.ToLocalTime():dd/MM/yyyy HH:mm}</p>
<table style=""border-collapse:collapse;width:100%;background:#f5f8fb"">
<tr style=""background:#1f4e79;color:#fff""><th style=""padding:4px 8px;text-align:left"">Concepto</th><th>Cant.</th><th style=""text-align:right"">Precio</th><th style=""padding:4px 8px;text-align:right"">Total</th></tr>
{filas}</table>
<p>Subtotal: {M(f.Subtotal)}<br>Descuento: -{M(f.MontoDescuento)}<br>{E(f.Impuesto)}: {M(f.MontoImpuestos)}<br>
<b>Total: {M(f.Total)}</b><br>Pagado: {M(f.TotalPagado)}</p>";

            return Envolver($"Factura {f.NumeroFactura}", contenido);
        }
    }
}
