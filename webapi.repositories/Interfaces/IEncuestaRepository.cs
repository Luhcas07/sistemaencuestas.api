using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Models;

namespace webapi.repositories.Interfaces
{
    public interface IEncuestaRepository
    {
        Task AgregarAsync(AddEncuestaRequest request);

        Task ModificarAsync(UpdateEncuestaRequest request);

        Task EliminarAsync(int id);

        Task JustificarAsync(JustificacionRequest request);

        Task<IEnumerable<Encuesta>> ListarAsync(ListEncuestaRequest request);

        Task<IEnumerable<Encuesta>> ListarAsync(DescargaBaseRequest request);

        Task<IEnumerable<Encuesta>> ListarAsync(KpiConcesionarioRequest request);

        Task<IEnumerable<Respuesta>> ListarRespuestasAsync(int idencuesta);

        Task<IEnumerable<Respuesta>> ListarRespuestasNpsAsync(ListEncuestaRequest request);

        Task<Encuesta?> BuscarAsync(int id);

        Task<HotAlert?> BuscarHotAlertAsync(int idencuesta);

        Task<string> BuscarEstadoAsync(int id);
    }
}
