using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/Catalogos")]
    [Authorize]
    public class CatalogosController : ControladorBase
    {
        private readonly ICatalogoLN _catalogoLN;

        public CatalogosController(ICatalogoLN catalogoLN)
        {
            _catalogoLN = catalogoLN;
        }

        // GET api/Catalogos/tipos-documento
        [HttpGet("tipos-documento")]
        public async Task<IActionResult> TiposDocumento(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarTiposDocumentoAsync(ct));
        }

        // GET api/Catalogos/tipos-cliente
        [HttpGet("tipos-cliente")]
        public async Task<IActionResult> TiposCliente(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarTiposClienteAsync(ct));
        }

        // GET api/Catalogos/tipos-habitacion
        [HttpGet("tipos-habitacion")]
        public async Task<IActionResult> TiposHabitacion(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarTiposHabitacionAsync(ct));
        }

        // GET api/Catalogos/estados
        [HttpGet("estados")]
        public async Task<IActionResult> Estados(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarEstadosAsync(ct));
        }

        // GET api/Catalogos/temporadas
        [HttpGet("temporadas")]
        public async Task<IActionResult> Temporadas(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarTemporadasAsync(ct));
        }

        // GET api/Catalogos/impuestos
        [HttpGet("impuestos")]
        public async Task<IActionResult> Impuestos(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarImpuestosAsync(ct));
        }

        // GET api/Catalogos/descuentos
        [HttpGet("descuentos")]
        public async Task<IActionResult> Descuentos(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarDescuentosAsync(ct));
        }

        // GET api/Catalogos/amenidades
        [HttpGet("amenidades")]
        public async Task<IActionResult> Amenidades(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarAmenidadesAsync(ct));
        }

        // GET api/Catalogos/tipos-cama
        [HttpGet("tipos-cama")]
        public async Task<IActionResult> TiposCama(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarTiposCamaAsync(ct));
        }

        // GET api/Catalogos/politicas-edad
        [HttpGet("politicas-edad")]
        public async Task<IActionResult> PoliticasEdad(CancellationToken ct)
        {
            return Responder(await _catalogoLN.ListarPoliticasEdadAsync(ct));
        }
    }
}