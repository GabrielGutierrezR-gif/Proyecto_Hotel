namespace Hotel_Utilitarios
{
    public class Paginado<T>
    {
        public List<T> Items { get; set; } = new();
        public int Pagina { get; set; }
        public int TamanoPagina { get; set; }
        public int Total { get; set; }
        public int TotalPaginas => TamanoPagina > 0 ? (int)Math.Ceiling((double)Total / TamanoPagina) : 0;

        public static (int paginaNormalizada, int tamanoNormalizado) Normalizar(int pagina, int tamanoPagina)
        {
            var p = pagina < 1 ? 1 : pagina;
            var t = tamanoPagina < 1 ? 20 : (tamanoPagina > 100 ? 100 : tamanoPagina);
            return (p, t);
        }

        public static Paginado<T> Crear(List<T> items, int pagina, int tamanoPagina, int total)
        {
            var (p, t) = Normalizar(pagina, tamanoPagina);
            return new Paginado<T>
            {
                Items = items,
                Pagina = p,
                TamanoPagina = t,
                Total = total
            };
        }
    }
}