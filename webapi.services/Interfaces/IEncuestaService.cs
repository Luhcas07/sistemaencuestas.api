using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Responses;

namespace webapi.services.Interfaces
{
    public interface IEncuestaService
    {
        Task AgregarAsync(AddEncuestaRequest request);

        Task ModificarAsync(UpdateEncuestaRequest request);

        Task EliminarAsync(int id);

        Task JustificarAsync(JustificacionRequest request);

        Task<ListResponse<EncuestaResponse>> ListarAsync(ListEncuestaRequest request);

        Task<EncuestaResponse> BuscarAsync(int id);

        Task<List<RespuestaResponse>> ListarRespuestasAsync(int idencuesta);

        Task<List<BarraApiladaResponse>> ListarBarraApiladaAsync(ListEncuestaRequest request);
    }
}
