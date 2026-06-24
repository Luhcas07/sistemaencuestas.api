using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Atencion;
using webapi.entities.Models;

namespace webapi.repositories.Interfaces
{
    public interface IAtencionRepository
    {
        Task AgregarAsync(AddAtencionRequest request);

        Task ModificarAsync(UpdateAtencionRequest request);

        Task<IEnumerable<Atencion>> ListarAsync(ListAtencionRequest request);

        Task<Atencion?> BuscarAsync(string buscar);

        Task<Dictionary<string, Atencion>> BuscarPorSeriesAsync(List<string> series);
    }
}
