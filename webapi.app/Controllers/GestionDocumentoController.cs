using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.services.Interfaces;

namespace webapi.app.Controllers
{
    [Route("api/v1/gestion-documento")]
    [ApiController]
    [Authorize]
    public class GestionDocumentoController(IGestionDocumentoService documentoService) : ControllerBase
    {
        private readonly IGestionDocumentoService _documentoService = documentoService;

        [HttpPost]
        public async Task<IActionResult> PostBaseLoad(
            [FromBody] CargaBaseRequest request
            )
        {
            try
            {
                if (request == null)
                {
                    return BadRequest("La solicitud no puede estar vacía");
                }
                var response = await _documentoService.CargarAtencionesAdync(request);
                if (response is byte[] archivo)
                {
                    byte[] result = archivo;
                    string fileName = $"Reporte_Duplicados_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    return File(result,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
                else if(response is bool respuesta_boolean)
                {
                    return Ok(new { answer = true, message = respuesta_boolean ? "Datos procesados correctamente" : "Datos no procesados." });
                }
                else
                {
                    return BadRequest("La respuesta es vacía");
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

        [HttpGet]
        public async Task<IActionResult> GetBaseDownload(
            [FromQuery] DescargaBaseRequest request
            )
        {
            try
            {
                byte[] result = await _documentoService.DescargarReporteExcelEncuestasAsync(request);
                if (result == null)
                {
                    return BadRequest(new { error = "No hay datos para llenar el excel" });
                }
                string fileName = $"Reporte_Encuestas_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                return File(result,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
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

        [HttpGet("reporte-concesionario")]
        public async Task<IActionResult> GetReport(
            [FromQuery] Guid idMarca,
            [FromQuery] Guid idEstudio,
            [FromQuery] Guid idArea,
            [FromQuery] Guid? idConcesionario,
            [FromQuery] Guid? idLocalidad,
            [FromQuery] string? periodosJson = null,
            [FromQuery] bool esPdf = false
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
                    IdEstudio = idEstudio,
                    IdArea = idArea,
                    IdLocalidad = idLocalidad,
                    Periodos = periodos,
                    IdConcesionario = idConcesionario
                };
                string file = "";
                byte[]? result = null;
                string fileName = "";
                if (!esPdf)
                {
                    file = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    fileName = $"Reporte_Resumen_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    result = await _documentoService.DescargarReporteExcelConcesionarioAsync(request);
                }
                else
                {
                    file = "application/pdf";
                    fileName = $"Reporte_Resumen_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                    result = await _documentoService.DescargarReportePdfConcesionarioAsync(request);
                }
                if (result == null)
                {
                    return BadRequest(new { error = "No hay datos para llenar el reporte" });
                }
                return File(result, file, fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error: {ex.Message}"
                });
            }
        }

        [HttpGet("reporte-asesor")]
        public async Task<IActionResult> GetReport(
            [FromQuery] Guid idMarca,
            [FromQuery] Guid idEstudio,
            [FromQuery] Guid idArea,
            [FromQuery] Guid? idConcesionario,
            [FromQuery] Guid? idLocalidad,
            [FromQuery] Guid? idAsesor,
            [FromQuery] string? periodosJson = null,
            [FromQuery] bool esPdf = false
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
                    IdLocalidad = idLocalidad,
                    IdAsesor = idAsesor,
                    Periodos = periodos,
                    IdConcesionario = idConcesionario
                };
                string file = "";
                byte[]? result = null;
                string fileName = "";
                if (!esPdf)
                {
                    file = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    fileName = $"Reporte_Resumen_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    result = await _documentoService.DescargarReporteExcelAsesorAsync(request);
                }
                else
                {
                    file = "application/pdf";
                    fileName = $"Reporte_Resumen_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                    result = await _documentoService.DescargarReportePdfAsesorAsync(request);
                }
                if (result == null)
                {
                    return BadRequest(new { error = "No hay datos para llenar el reporte" });
                }
                return File(result, file, fileName);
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

        [HttpGet("reporte-hot-alert")]
        public async Task<IActionResult> GetReport(
            [FromQuery] int pagina,
            [FromQuery] int tamanioPagina,
            [FromQuery] Guid idMarca,
            [FromQuery] Guid idEstudio,
            [FromQuery] Guid idArea,
            [FromQuery] int anio,
            [FromQuery] int? mes = null,
            [FromQuery] Guid? idConcesionario = null,
            [FromQuery] Guid? idAsesor = null,
            [FromQuery] string? buscar = null,
            [FromQuery] int? idEstadoAtencion = null,
            [FromQuery] bool tieneHotAlert = false,
            [FromQuery] string? periodosJson = null,
            [FromQuery] bool esPdf = false
            )
        {
            try
            {
                var request = new ListEncuestaRequest
                {
                    IdMarca = idMarca,
                    IdEstudio = idEstudio,
                    IdArea = idArea,
                    IdConcesionario = idConcesionario,
                    IdAsesor = idAsesor,
                    Anio = anio,
                    Mes = mes,
                    Buscar = buscar,
                    IdEstadoAtencion = idEstadoAtencion,
                    Pagina = pagina,
                    TamanioPagina = tamanioPagina,
                    TieneHotAlert = tieneHotAlert
                };
                string file = "";
                byte[]? result = null;
                string fileName = "";
                if (!esPdf)
                {
                    file = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    fileName = $"Reporte_Hot_Alert_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    result = await _documentoService.DescargarReporteExcelHotAlertAsync(request);
                }
                else
                {
                    file = "application/pdf";
                    fileName = $"Reporte_Hot_Alert_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                    result = await _documentoService.DescargarReportePdfHotAlertAsync(request);
                }
                if (result == null)
                {
                    return BadRequest(new { error = "No hay datos para llenar el reporte" });
                }
                return File(result, file, fileName);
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
