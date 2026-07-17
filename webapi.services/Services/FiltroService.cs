using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Asesor;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.services.Interfaces;

namespace webapi.services.Services
{
    public class FiltroService(IFiltroRepository filtroRepository, IEmpresaRepository empresaRepository, IAsesorRepository asesorRepository) : IFiltroService
    {
        private readonly IFiltroRepository _filtroRepository = filtroRepository;

        private readonly IEmpresaRepository _empresaRepository = empresaRepository;

        private readonly IAsesorRepository _asesorRepository = asesorRepository;

        public async Task<List<AnioResponse>> ListarAnioAsync(ListAnioRequest request)
        {
            IEnumerable<int> anios = await _filtroRepository.ListarAnioAsync(request);
            return anios
                .Select(a => new AnioResponse(a))
                .ToList();
        }

        public async Task<List<AreaResponse>> ListarAreaAsync(ListAreaRequest request)
        {
            IEnumerable<Area> areas = await _empresaRepository.ListarAreasAsync(request);
            return areas
                .Select(a => new AreaResponse(a))
                .ToList();
        }

        public async Task<List<AsesorResponse>> ListarAsesorAsync(ListAsesorRequest request)
        {
            IEnumerable<Asesor> asesores = await _asesorRepository.ListarAsync(request);
            return asesores
                .Select(a => new AsesorResponse(a))
                .ToList();
        }

        public async Task<List<ConcesionarioResponse>> ListarConcesionarioAsync(ListConcesionarioRequest request)
        {
            IEnumerable<Concesionario> concesionarios = await _empresaRepository.ListarConcesionariosAsync(request);
            return concesionarios
                .Select(c => new ConcesionarioResponse(c))
                .ToList();
        }

        public async Task<List<EstadoAtencionResponse>> ListarEstadosAtencionAsync()
        {
            IEnumerable<EstadoAtencion> estados = await _empresaRepository.ListarEstadosAtencionAsync();
            return estados
                .Select(e => new EstadoAtencionResponse(e))
                .ToList();
        }

        public async Task<List<EstudioResponse>> ListarEstudioAsync(ListEstudioRequest request)
        {
            IEnumerable<Estudio> estudios = await _empresaRepository.ListarEstudiosAsync(request);
            return estudios
                .Select(e => new EstudioResponse(e))
                .ToList();
        }

        public async Task<List<LocalidadResponse>> ListarLocalidadAsync(ListLocalidadRequest request)
        {
            IEnumerable<Localidad> locales = await _empresaRepository.ListarLocalidadesAsync(request);
            return locales
                .Select(l => new LocalidadResponse(l))
                .ToList();
        }

        public async Task<List<MarcaResponse>> ListarMarcaAsync(ListMarcaRequest request)
        {
            IEnumerable<Marca> marcas = await _empresaRepository.ListarMarcasAsync(request);
            return marcas
                .Select(m => new MarcaResponse(m))
                .ToList();
        }

        public async Task<List<MesResponse>> ListarMesAsync(ListMesRequest request)
        {
            IEnumerable<int> meses = await _filtroRepository.ListarMesAsync(request);
            return meses
                .Select(m => new MesResponse(m))
                .OrderBy(m => m.Etiqueta)
                .ToList();
        }

        public async Task<List<PeriodoResponse>> ListarPeriodoAsync(ListPeriodoRequest request)
        {
            IDictionary<int, IEnumerable<int>> periodos = await _filtroRepository.ListarPeriodoAsync(request);
            return periodos
                .Select(p => new PeriodoResponse()
                {
                    Anio = !request.Anio.HasValue ? p.Key : request.Anio.Value,
                    Meses = p.Value.ToList()
                })
                .ToList();
        }

        public async Task<List<RolResponse>> ListarRolesAsync()
        {
            try
            {
                IEnumerable<Rol> roles = await _empresaRepository.ListarRolesAsync();
                List<RolResponse> respuesta = new List<RolResponse>();
                Rol? rol_adm = roles.FirstOrDefault(r => r.Id == new Guid("7D852CAA-6D86-4BAA-A696-A1372910D3EC"));
                if(rol_adm != null)
                {
                    respuesta.Add(new RolResponse(rol_adm));
                }
                Rol? rol_ope = roles.FirstOrDefault(r => r.Id == new Guid("E9191FC3-2E99-44BF-82CF-96A598E6CC21"));
                if(rol_ope != null)
                {
                    respuesta.Add(new RolResponse(rol_ope));
                }
                Rol? rol_emp = roles.FirstOrDefault(r => r.Id == new Guid("B5A12C18-6AA5-4AA7-ADAD-907A1BD4F16C"));
                if(rol_emp != null)
                {
                    respuesta.Add(new RolResponse(rol_emp));
                }
                Rol? rol_mar = roles.FirstOrDefault(r => r.Id == new Guid("56596CBB-B507-44DB-8C73-1E699533A507"));
                if(rol_mar != null)
                {
                    respuesta.Add(new RolResponse(rol_mar));
                }
                Rol? rol_con = roles.FirstOrDefault(r => r.Id == new Guid("E3C97739-05DB-45DC-8801-81104C8FC461"));
                if(rol_con != null)
                {
                    respuesta.Add(new RolResponse(rol_con));
                }
                Rol? rol_loc = roles.FirstOrDefault(r => r.Id == new Guid("9D994231-038F-4F6B-AF68-FE3D2A88D3E6"));
                if(rol_loc != null)
                {
                    respuesta.Add(new RolResponse(rol_loc));
                }
                Rol? rol_gen = roles.FirstOrDefault(r => r.Id == new Guid("C9949BB6-392E-4733-B8D3-A4FC31DCACC2"));
                if(rol_gen != null)
                {
                    respuesta.Add(new RolResponse(rol_gen));
                }
                return respuesta;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
