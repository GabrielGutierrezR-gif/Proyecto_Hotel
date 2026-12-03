namespace Hotel_Utilitarios
{
    // Políticas configurables del hotel (sección "Hotel" en appsettings.json)
    public class PoliticasHotel
    {
        // Hora límite de salida (hora local del servidor = hora del hotel)
        public int HoraCheckOut { get; set; } = 12;

        // Recargo por salida tardía: % de la tarifa de una noche (de todas las habitaciones de la reservación)
        public decimal PorcentajeLateCheckOut { get; set; } = 50m;
    }
}
