using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Dtos.Responses;
using webapi.services.Interfaces;

namespace webapi.app.Controllers
{
    [Route("api/v1/kpi")]
    [ApiController]
    [Authorize]
    public class KpiController(IKpiService kpiService) : ControllerBase
    {
        private readonly IKpiService _kpiService = kpiService;

        [HttpGet("kpi-concesionario")]
        public async Task<IActionResult> GetKpi(
            [FromQuery] Guid idMarca,
            [FromQuery] Guid idEstudio,
            [FromQuery] Guid idArea,
            [FromQuery] Guid? idConcesionario,
            [FromQuery] Guid? idLocalidad,
            [FromQuery] string? periodosJson = null
            )
        {
            try
            {
                List<PeriodoRequest> periodos = new List<PeriodoRequest>();
                periodos = JsonSerializer.Deserialize<List<PeriodoRequest>>(periodosJson ?? "[]",
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<PeriodoRequest>();
                var request = new KpiConcesionarioRequest
                {
                    IdMarca = idMarca,
                    IdConcesionario = idConcesionario,
                    IdLocalidad = idLocalidad,
                    IdEstudio = idEstudio,
                    IdArea = idArea,
                    Periodos = periodos
                };
                KpiConcesionarioResponse rpt = await _kpiService.ObtenerKpisConcesionarioAsync(request);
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

        [HttpGet("kpi-asesor")]
        public async Task<IActionResult> GetKpi(
            [FromQuery] Guid idMarca,
            [FromQuery] Guid idEstudio,
            [FromQuery] Guid idArea,
            [FromQuery] Guid? idConcesionario,
            [FromQuery] Guid? idLocalidad,
            [FromQuery] Guid? idAsesor,
            [FromQuery] string? periodosJson = null
            )
        {
            try
            {
                List<PeriodoRequest> periodos = new List<PeriodoRequest>();
                periodos = JsonSerializer.Deserialize<List<PeriodoRequest>>(periodosJson ?? "[]",
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<PeriodoRequest>();
                var request = new KpiAsesorRequest
                {
                    IdMarca = idMarca,
                    IdEstudio = idEstudio,
                    IdArea = idArea,
                    IdConcesionario = idConcesionario,
                    IdLocalidad = idLocalidad,
                    IdAsesor = idAsesor,
                    Periodos = periodos
                };
                KpiAsesorResponse rpt = await _kpiService.ObtenerKpisAsesorAsync(request);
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
