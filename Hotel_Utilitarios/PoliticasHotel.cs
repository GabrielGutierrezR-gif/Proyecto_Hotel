namespace Hotel_Utilitarios
{
    // Políticas configurables del hotel (sección "Hotel" en appsettings.json)
    public class PoliticasHotel
    {
        // Hora límite de salida (hora local del servidor = hora del hotel)
        public int HoraCheckOut { get; set; } = 12;

        // Recargo por salida tardía: % de la tarifa de una noche (de todas las habitaciones de la reservación)
        public decimal PorcentajeLateCheckOut { get; set; } = 50m;

        // Restaurante: recargo por servicio a la habitación (% sobre el subtotal con descuento)
        public decimal PorcentajeRecargoRoomService { get; set; } = 10m;

        // Impuesto que se aplica a los pedidos del restaurante (código de la tabla Impuestos)
        public string CodigoImpuestoRestaurante { get; set; } = "IVA_16";
    }
}
