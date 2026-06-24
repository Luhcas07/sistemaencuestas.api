using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Asesor;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Dtos.Responses;
using webapi.services.Interfaces;

namespace webapi.app.Controllers
{
    [Route("api/v1/filtro")]
    [ApiController]
    [Authorize]
    public class FiltroController(IFiltroService filtroService) : ControllerBase
    {
        private readonly IFiltroService _filtroService = filtroService;

        [HttpGet("marcas")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListMarcaRequest request
            )
        {
            try
            {
                List<MarcaResponse> rpt = await _filtroService.ListarMarcaAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("estudios")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListEstudioRequest request
            )
        {
            try
            {
                List<EstudioResponse> rpt = await _filtroService.ListarEstudioAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("areas")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListAreaRequest request
            )
        {
            try
            {
                List<AreaResponse> rpt = await _filtroService.ListarAreaAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("concesionarios")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListConcesionarioRequest request
            )
        {
            try
            {
                List<ConcesionarioResponse> rpt = await _filtroService.ListarConcesionarioAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("locales")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListLocalidadRequest request
            )
        {
            try
            {
                List<LocalidadResponse> rpt = await _filtroService.ListarLocalidadAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("asesores")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListAsesorRequest request
            )
        {
            try
            {
                List<AsesorResponse> rpt = await _filtroService.ListarAsesorAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("anios")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListAnioRequest request
            )
        {
            try
            {
                List<AnioResponse> rpt = await _filtroService.ListarAnioAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("meses")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListMesRequest request
            )
        {
            try
            {
                List<MesResponse> rpt = await _filtroService.ListarMesAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("periodos")]
        public async Task<IActionResult> GetList(
            [FromQuery] ListPeriodoRequest request
            )
        {
            try
            {
                List<PeriodoResponse> rpt = await _filtroService.ListarPeriodoAsync(request);
                return Ok(rpt);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("roles")]
        public async Task<IActionResult> GetListRole()
        {
            try
            {
                List<RolResponse> respuesta = await _filtroService.ListarRolesAsync();
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("estados-atencion")]
        public async Task<IActionResult> GetListStatus()
        {
            try
            {
                List<EstadoAtencionResponse> respuesta = await _filtroService.ListarEstadosAtencionAsync();
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }
    }
}
