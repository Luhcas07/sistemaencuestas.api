using webapi.entities.Dtos.Requests.Asesor;
using webapi.entities.Models;

namespace webapi.repositories.Interfaces
{
    public interface IAsesorRepository
    {
        Task AgregarAsync(AddAsesorRequest request);

        Task ModificarAsync(UpdateAsesorRequest request);

        Task<IEnumerable<Asesor>> ListarAsync(ListAsesorRequest request);

        Task<Asesor?> BuscarAsync(Guid id);

        Task<Asesor?> BuscarAsync(string buscar);
    }
}
