using webapi.entities.Dtos.Requests.Usuario;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;

namespace webapi.services.Interfaces
{
    public interface IUsuarioService
    {
        Task<AutorizacionResponse> ConfirmarSesionAsync(AutorizacionRequest request);

        Task AgregarAsync(AddUsuarioRequest request);

        Task ModificarAsync(UpdateUsuarioRequest request);

        Task CambiarContraseniaAsync(CambiarContraseniaRequest request);

        Task CambiarEstadoAsync(Guid id);

        Task RegistrarUltimaSesionAsync(Guid id);

        Task<ListResponse<UsuarioResponse>> ListarAsync(ListUsuarioRequest request);

        Task<UsuarioResponse?> BuscarAsync(Guid idusuario);

        Task<List<MenuResponse>> ListarMenuAsync();

        Task<List<MarcaResponse>> BuscarMarcasAsync(Guid idusuario);

        Task<List<AreaResponse>> BuscarAreasAsync(Guid idusuario);

        Task<List<ConcesionarioResponse>> BuscarConcesionariosAsync(Guid idusuario);

        Task<(Usuario usuario, string sessionId, string codigo)> ValidarCredencialesAsync(AutorizacionRequest request);

        Task<AutorizacionResponse> ObtenerDatosUsuarioAsync(Guid idUsuario);
    }
}
