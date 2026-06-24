using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webapi.entities.Dtos.Requests.Atencion;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Dtos.Responses;
using webapi.services.Interfaces;

namespace webapi.app.Controllers
{
    [Route("api/v1/atencion")]
    [ApiController]
    [Authorize]
    public class AtencionController(IAtencionService atencionService) : ControllerBase
    {
        private readonly IAtencionService _atencionService = atencionService;

        [HttpGet]
        public async Task<IActionResult> GetListPage(
            [FromQuery] ListAtencionRequest request
            )
        {
            try
            {
                ListResponse<AtencionResponse> rpt = await _atencionService.ListarAsync(request);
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

        [HttpGet("cuestionario")]
        public async Task<IActionResult> GetQuestionnaire(
            [FromQuery] ListCuestionarioRequest request
            )
        {
            try
            {
                CuestionarioResponse? cuestionario = await _atencionService.BuscarCuestionarioAsync(request);
                if (cuestionario == null)
                {
                    return NotFound($"Cuestionario no encontrado.");
                }
                cuestionario.Preguntas = await _atencionService.ListarPreguntasAsync(cuestionario.Id);
                return Ok(cuestionario);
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
