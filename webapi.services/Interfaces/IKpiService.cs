using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Dtos.Responses;

namespace webapi.services.Interfaces
{
    public interface IKpiService
    {
        Task<KpiAsesorResponse> ObtenerKpisAsesorAsync(KpiAsesorRequest request);

        Task<KpiConcesionarioResponse> ObtenerKpisConcesionarioAsync(KpiConcesionarioRequest request);
    }
}
