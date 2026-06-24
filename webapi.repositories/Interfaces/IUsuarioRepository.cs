using webapi.entities.Dtos.Requests.Usuario;
using webapi.entities.Models;

namespace webapi.repositories.Interfaces
{
    public interface IUsuarioRepository
    {
        Task AgregarAsync(AddUsuarioRequest request);

        Task ModificarAsync(UpdateUsuarioRequest request);

        Task CambiarContraseniaAsync(CambiarContraseniaRequest request);

        Task CambiarEstadoAsync(Guid id);

        Task RegistrarUltimaSesionAsync(Guid id);

        Task<IEnumerable<Usuario>> ListarAsync(ListUsuarioRequest request);

        Task<Usuario?> BuscarAsync(string usuariocorreo);

        Task<Usuario?> BuscarAsync(Guid idusuario);

        Task<IEnumerable<Marca>> BuscarMarcasAsync(Guid idusuario);

        Task<IEnumerable<Area>> BuscarAreasAsync(Guid idusuario);

        Task<IEnumerable<Concesionario>> BuscarConcesionariosAsync(Guid idusuario);
    }
}
