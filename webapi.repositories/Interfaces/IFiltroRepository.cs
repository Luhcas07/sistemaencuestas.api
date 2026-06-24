using webapi.entities.Dtos.Requests;
using webapi.entities.Models;

namespace webapi.repositories.Interfaces
{
    public interface IFiltroRepository
    {
        Task<IEnumerable<int>> ListarAnioAsync(ListAnioRequest request);

        Task<IEnumerable<int>> ListarMesAsync(ListMesRequest request);

        Task<IDictionary<int, IEnumerable<int>>> ListarPeriodoAsync(ListPeriodoRequest request);
    }
}
