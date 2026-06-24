using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Models;

namespace webapi.repositories.Interfaces
{
    public interface IEmpresaRepository
    {
        Task<IEnumerable<Marca>> ListarMarcasAsync(ListMarcaRequest request);

        Task<IEnumerable<Estudio>> ListarEstudiosAsync(ListEstudioRequest request);

        Task<IEnumerable<Area>> ListarAreasAsync(ListAreaRequest request);

        Task<IEnumerable<Concesionario>> ListarConcesionariosAsync(ListConcesionarioRequest request);

        Task<IEnumerable<Localidad>> ListarLocalidadesAsync(ListLocalidadRequest request);

        Task<IEnumerable<Empresa>> ListarEmpresasAsync(Guid idusuario);

        Task<IEnumerable<Marca>> ListarMarcasAsync(Guid idusuario);

        Task<IEnumerable<Area>> ListarAreasAsync(Guid idusuario);

        Task<IEnumerable<Concesionario>> ListarConcesionariosAsync(Guid idusuario);

        Task<IEnumerable<Localidad>> ListarLocalidadesAsync(Guid idusuario);

        Task<Dictionary<string, Concesionario>> BuscarConcesionariosAsync(List<string> concesionarios);

        Task<Dictionary<string, Localidad>> BuscarLocalesAsync(List<string> codigos);

        Task<IEnumerable<Region>> ListarRegionesAsync();

        Task<IEnumerable<EstadoAtencion>> ListarEstadosAtencionAsync();

        Task<IEnumerable<Rol>> ListarRolesAsync();

        Task<Marca?> BuscarMarcaAsync(Guid id);

        Task<Estudio?> BuscarEstudioAsync(Guid id);
        
        Task<Area?> BuscarAreaAsync(Guid id);
        
        Task<Concesionario?> BuscarConcesionarioAsync(Guid id);
        
        Task<Localidad?> BuscarLocalAsync(Guid id);
        
        Task<Concesionario?> BuscarConcesionarioAsync(string buscar);

        Task<Region?> BuscarRegionAsync(Guid id);

        Task<EstadoAtencion?> BuscarEstadoAtencionAsync(int id);

        Task<Cuestionario?> BuscarCuestionarioAsync(ListCuestionarioRequest request);

        Task<IEnumerable<Pregunta>> ListarPreguntasAsync(int id);

        Task<CondicionPregunta?> BuscarCondicionAsync(int idpregunta);

        Task<IEnumerable<Menu>> ListarMenuAsync();

        Task<IEnumerable<Menu>> ListarMenuAsync(Guid idrol);
    }
}
