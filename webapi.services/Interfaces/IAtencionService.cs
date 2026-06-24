using webapi.entities.Dtos.Requests.Atencion;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Dtos.Responses;

namespace webapi.services.Interfaces
{
    public interface IAtencionService
    {
        Task<ListResponse<AtencionResponse>> ListarAsync(ListAtencionRequest request);

        Task<CuestionarioResponse?> BuscarCuestionarioAsync(ListCuestionarioRequest request);

        Task<List<PreguntaResponse>> ListarPreguntasAsync(int id);
    }
}
