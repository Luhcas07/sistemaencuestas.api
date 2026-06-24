using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Asesor;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;

namespace webapi.services.Interfaces
{
    public interface IFiltroService
    {
        Task<List<AnioResponse>> ListarAnioAsync(ListAnioRequest request);

        Task<List<MesResponse>> ListarMesAsync(ListMesRequest request);

        Task<List<PeriodoResponse>> ListarPeriodoAsync(ListPeriodoRequest request);

        Task<List<MarcaResponse>> ListarMarcaAsync(ListMarcaRequest request);

        Task<List<EstudioResponse>> ListarEstudioAsync(ListEstudioRequest request);

        Task<List<AreaResponse>> ListarAreaAsync(ListAreaRequest request);

        Task<List<ConcesionarioResponse>> ListarConcesionarioAsync(ListConcesionarioRequest request);

        Task<List<LocalidadResponse>> ListarLocalidadAsync(ListLocalidadRequest request);

        Task<List<AsesorResponse>> ListarAsesorAsync(ListAsesorRequest request);

        Task<List<RolResponse>> ListarRolesAsync();

        Task<List<EstadoAtencionResponse>> ListarEstadosAtencionAsync();
    }
}
