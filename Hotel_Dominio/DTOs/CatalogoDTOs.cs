using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    // ===================== CATÁLOGOS =====================

    public class CatalogoItemDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Codigo { get; set; }
        public bool Activo { get; set; }
    }

    public class TipoHabitacionCatalogoDto : CatalogoItemDto
    {
        public int CapacidadBaseAdultos { get; set; }
        public int CapacidadMaximaAdultos { get; set; }
        public int CapacidadMaximaNinos { get; set; }
        public decimal PrecioBasePorNoche { get; set; }
        public decimal CargoPersonaAdicional { get; set; }
    }

    public class EstadoCatalogoDto
    {
        public int Id { get; set; }
        public string Entidad { get; set; } = string.Empty;
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
    }

    public class TemporadaCatalogoDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string TipoTemporada { get; set; } = string.Empty;
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public decimal PorcentajeAjuste { get; set; }
        public decimal PorcentajeRecargoFinSemana { get; set; }
        public bool Activo { get; set; }
    }

    public class ImpuestoCatalogoDto : CatalogoItemDto
    {
        public decimal Porcentaje { get; set; }
        public bool AplicaHospedaje { get; set; }
        public bool AplicaRestaurante { get; set; }
    }

    public class DescuentoCatalogoDto : CatalogoItemDto
    {
        public string TipoValor { get; set; } = string.Empty;
        public decimal Valor { get; set; }
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public bool AplicaHospedaje { get; set; }
        public bool AplicaRestaurante { get; set; }
    }

    public class PoliticaEdadCatalogoDto : CatalogoItemDto
    {
        public string Categoria { get; set; } = string.Empty;
        public int EdadMinima { get; set; }
        public int EdadMaxima { get; set; }
        public decimal PorcentajeTarifa { get; set; }
    }

    public class AmenidadeCatalogoDto : CatalogoItemDto { }

    public class TipoCamaCatalogoDto : CatalogoItemDto
    {
        public int CapacidadPersonas { get; set; }
    }
}