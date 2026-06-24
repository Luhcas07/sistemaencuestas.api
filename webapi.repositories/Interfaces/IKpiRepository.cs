using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;

namespace webapi.repositories.Interfaces
{
    public interface IKpiRepository
    {
        Task<IEnumerable<KpiCsAsesor>> ListarKpisCsAsesorAsync(KpiAsesorRequest request);

        Task<IEnumerable<KpiCsIndicadorAsesor>> ListarKpiIndicadoresCsAsesorAsync(KpiAsesorRequest request);

        Task<IEnumerable<KpiCsIndicadorEntrega>> ListarKpiIndicadoresCsEntregaAsync(KpiAsesorRequest request);

        Task<IEnumerable<KpiCsEntrega>> ListarKpisCsEntregaAsync(KpiAsesorRequest request);

        Task<IEnumerable<KpiCsConcesionario>> ListarKpisCsConcesionarioAsync(KpiConcesionarioRequest request);

        Task<IEnumerable<KpiCsIndicadorConcesionario>> ListarKpiIndicadoresCsConcesionarioAsync(KpiConcesionarioRequest request);

        Task<IEnumerable<KpiNpsConcesionario>> ListarKpisNpsConcesionarioAsync(KpiConcesionarioRequest request);

        Task<IEnumerable<KpiReporteAsesor>> ListarKpisReporteAsesorAsync(KpiAsesorRequest request);

        Task<IEnumerable<KpiReporteIndicadorAsesor>> ListarKpisReporteIndicadorAsesorAsync(int idkpi);

        Task<IEnumerable<KpiReporteIndicadorAsesor>> ListarKpisReporteIndicadorAsesorAsync(List<int> idskpi);

        Task<IEnumerable<KpiReporteConcesionario>> ListarKpisReporteConcesionarioAsync(KpiAsesorRequest request);

        Task<IEnumerable<KpiReporteConcesionario>> ListarKpisReporteConcesionarioRegionAsync(KpiAsesorRequest request);

        Task<IEnumerable<KpiReporteIndicadorConcesionario>> ListarKpisReporteIndicadorConcesionarioAsync(int idkpi);

        Task<IEnumerable<KpiReporteIndicadorConcesionario>> ListarKpisReporteIndicadorConcesionarioAsync(List<int> idskpi);

        Task<IEnumerable<KpiReporteGeneral>> ListarKpisReporteGeneralAsync(KpiConcesionarioRequest request);

        Task<IEnumerable<KpiReporteGeneral>> ListarKpisReporteGeneralRegionAsync(KpiConcesionarioRequest request);

        Task<IEnumerable<KpiReporteIndicadorGeneral>> ListarKpisReporteIndicadorGeneralAsync(int idkpi);

        Task<IEnumerable<KpiReporteIndicadorGeneral>> ListarKpisReporteIndicadorGeneralAsync(List<int> idskpi);
    }
}
