using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Responses;
using webapi.services.Interfaces;

namespace webapi.app.Controllers
{
    [Route("api/v1/encuesta")]
    [ApiController]
    [Authorize]
    public class EncuestaController(IEncuestaService encuestaService) : ControllerBase
    {
        private readonly IEncuestaService _encuestaService = encuestaService;

        [HttpPost]
        public async Task<IActionResult> Post(
            [FromBody] AddEncuestaRequest request
            )
        {
            try
            {
                if (request == null)
                {
                    return BadRequest("La solicitud no puede estar vacía");
                }
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString) && Guid.TryParse(idUserString, out Guid performendby))
                {
                    await _encuestaService.AgregarAsync(request);
                    return Ok(new { answer = true, message = "Encuesta agregada correctamente." });
                }
                else
                {
                    return Unauthorized("Usuario no autenticado");
                }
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

        [HttpPut]
        public async Task<IActionResult> Put(
            [FromBody] UpdateEncuestaRequest request
            )
        {
            try
            {
                if (request == null)
                {
                    return BadRequest("La solicitud no puede estar vacía");
                }
                Guid performendby;
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString) && Guid.TryParse(idUserString, out performendby))
                {
                    await _encuestaService.ModificarAsync(request);
                    return Ok(new { answer = true, message = "Encuesta actualizada correctamente." });
                }
                else
                {
                    return Unauthorized("Usuario no autenticado");
                }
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

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(
            int id
            )
        {
            try
            {
                Guid performendby;
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString) && Guid.TryParse(idUserString, out performendby))
                {
                    await _encuestaService.EliminarAsync(id);
                    return Ok(new { answer = true, message = "Encuesta eliminada correctamente." });
                }
                else
                {
                    return Unauthorized("Usuario no autenticado");
                }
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

        [HttpPut("justificar")]
        public async Task<IActionResult> PutUpdateJustification(
            [FromBody] JustificacionRequest request
            )
        {
            try
            {
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString))
                {
                    await _encuestaService.JustificarAsync(request);
                    return Ok(new { answer = true, message = "Justificación registrada correctamente." });
                }
                else
                {
                    return Unauthorized("Usuario no autenticado");
                }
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

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(
            int id
            )
        {
            try
            {
                EncuestaResponse respuesta = await _encuestaService.BuscarAsync(id);
                respuesta.Respuestas = await _encuestaService.ListarRespuestasAsync(id);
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

        [HttpGet]
        public async Task<IActionResult> GetListPage(
            [FromQuery] int pagina,
            [FromQuery] int tamanioPagina,
            [FromQuery] string? buscar,
            [FromQuery] Guid idMarca,
            [FromQuery] Guid idEstudio,
            [FromQuery] Guid idArea,
            [FromQuery] Guid? idConcesionario,
            [FromQuery] Guid? idLocalidad,
            [FromQuery] Guid? idAsesor,
            [FromQuery] int? IdEstadoAtencion,
            [FromQuery] int anio,
            [FromQuery] bool tieneHotAlert = false,
            [FromQuery] bool? esNeutro = null,
            [FromQuery] int? mes = null
            )
        {
            try
            {
                var request = new ListEncuestaRequest
                {
                    Pagina = pagina,
                    TamanioPagina = tamanioPagina,
                    Buscar = buscar,
                    IdMarca = idMarca,
                    IdEstudio = idEstudio,
                    IdArea = idArea,
                    IdConcesionario = idConcesionario,
                    IdLocalidad = idLocalidad,
                    IdAsesor = idAsesor,
                    IdEstadoAtencion = IdEstadoAtencion,
                    TieneHotAlert = tieneHotAlert,
                    EsNeutro = esNeutro,
                    Anio = anio,
                    Mes = mes
                };
                ListResponse<EncuestaResponse> rpt = await _encuestaService.ListarAsync(request);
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

        [HttpGet("grafico")]
        public async Task<IActionResult> GetChart(
            [FromQuery] int pagina,
            [FromQuery] int tamanioPagina,
            [FromQuery] string? buscar,
            [FromQuery] Guid idMarca,
            [FromQuery] Guid idEstudio,
            [FromQuery] Guid idArea,
            [FromQuery] Guid? idConcesionario,
            [FromQuery] Guid? idLocalidad,
            [FromQuery] Guid? idAsesor,
            [FromQuery] int? IdEstadoAtencion,
            [FromQuery] int anio,
            [FromQuery] bool tieneHotAlert = false,
            [FromQuery] bool? esNeutro = null,
            [FromQuery] int? mes = null
            )
        {
            try
            {
                var request = new ListEncuestaRequest
                {
                    Pagina = pagina,
                    TamanioPagina = tamanioPagina,
                    Buscar = buscar,
                    IdMarca = idMarca,
                    IdEstudio = idEstudio,
                    IdArea = idArea,
                    IdConcesionario = idConcesionario,
                    IdLocalidad = idLocalidad,
                    IdAsesor = idAsesor,
                    IdEstadoAtencion = IdEstadoAtencion,
                    TieneHotAlert = tieneHotAlert,
                    EsNeutro = esNeutro,
                    Anio = anio,
                    Mes = mes
                };
                List<BarraApiladaResponse> rpt = await _encuestaService.ListarBarraApiladaAsync(request);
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
    }
}
