using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Requests.Kpi;

namespace webapi.services.Interfaces
{
    public interface IGestionDocumentoService
    {
        Task<object> CargarAtencionesAdync(CargaBaseRequest request);

        Task<byte[]> DescargarReporteExcelEncuestasAsync(DescargaBaseRequest request);

        Task<byte[]> DescargarReporteExcelAsesorAsync(KpiAsesorRequest request);

        Task<byte[]> DescargarReporteExcelConcesionarioAsync(KpiConcesionarioRequest request);

        Task<byte[]> DescargarReporteExcelHotAlertAsync(ListEncuestaRequest request);

        Task<byte[]> DescargarReportePdfAsesorAsync(KpiAsesorRequest request);

        Task<byte[]> DescargarReportePdfConcesionarioAsync(KpiConcesionarioRequest request);

        Task<byte[]> DescargarReportePdfHotAlertAsync(ListEncuestaRequest request);
    }
}
