using webapi.entities.Dtos.Requests.Usuario;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.services.Interfaces;
using webapi.utils.Interfaces;

namespace webapi.services.Services
{
    public class UsuarioService(IUsuarioRepository usuarioRepository, IEmpresaRepository empresaRepository, IContraseniaCodificarUtil contraseniaUtil, IDobleFactorService dobleFactorService) : IUsuarioService
    {
        private readonly IUsuarioRepository _usuarioRepository = usuarioRepository;

        private readonly IEmpresaRepository _empresaRepository = empresaRepository;

        private readonly IContraseniaCodificarUtil _contraseniaUtil = contraseniaUtil;

        private readonly IDobleFactorService _dobleFactorService = dobleFactorService;

        public async Task AgregarAsync(AddUsuarioRequest request)
        {
            try
            {
                if(request == null)
                {
                    throw new Exception("El usuario no puede estar vacío.");
                }
                await _usuarioRepository.AgregarAsync(request);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<List<AreaResponse>> BuscarAreasAsync(Guid idusuario)
        {
            try
            {
                Usuario? usuario = await _usuarioRepository.BuscarAsync(idusuario);
                if (usuario == null)
                {
                    throw new Exception("No se encontró el usuario.");
                }
                IEnumerable<Area> areas = await _usuarioRepository.BuscarAreasAsync(idusuario);
                return areas
                    .Select(a => new AreaResponse(a))
                    .ToList();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<UsuarioResponse?> BuscarAsync(Guid idusuario)
        {
            try
            {
                Usuario? usuario = await _usuarioRepository.BuscarAsync(idusuario);
                if (usuario == null)
                {
                    throw new Exception("No se encontró el usuario.");
                }
                return new UsuarioResponse(usuario);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<List<ConcesionarioResponse>> BuscarConcesionariosAsync(Guid idusuario)
        {
            try
            {
                Usuario? usuario = await _usuarioRepository.BuscarAsync(idusuario);
                if (usuario == null)
                {
                    throw new Exception("No se encontró el usuario.");
                }
                IEnumerable<Concesionario> concesionarios = await _usuarioRepository.BuscarConcesionariosAsync(idusuario);
                return concesionarios
                    .Select(c => new ConcesionarioResponse(c))
                    .ToList();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<List<MarcaResponse>> BuscarMarcasAsync(Guid idusuario)
        {
            try
            {
                Usuario? usuario = await _usuarioRepository.BuscarAsync(idusuario);
                if (usuario == null)
                {
                    throw new Exception("No se encontró el usuario.");
                }
                IEnumerable<Marca> marcas = await _usuarioRepository.BuscarMarcasAsync(idusuario);
                return marcas
                    .Select(m => new MarcaResponse(m))
                    .ToList();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task CambiarContraseniaAsync(CambiarContraseniaRequest request)
        {
            try
            {
                if (request == null)
                {
                    throw new Exception("El usuario no puede estar vacío.");
                }
                await _usuarioRepository.CambiarContraseniaAsync(request);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task CambiarEstadoAsync(Guid id)
        {
            try
            {
                await _usuarioRepository.CambiarEstadoAsync(id);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<AutorizacionResponse> ConfirmarSesionAsync(AutorizacionRequest request)
        {
            try
            {
                if(string.IsNullOrEmpty(request.UsuarioCorreo))
                {
                    throw new Exception("Tiene que ingresar el usuario o correo.");
                }
                Usuario? usuario = await _usuarioRepository.BuscarAsync(request.UsuarioCorreo);
                if (usuario == null)
                {
                    throw new Exception("No se encontró el usuario.");
                }
                await _usuarioRepository.RegistrarUltimaSesionAsync(usuario.Id);
                usuario = await _usuarioRepository.BuscarAsync(request.UsuarioCorreo) ?? new Usuario();
                if (!string.IsNullOrEmpty(request.Contrasenia) && _contraseniaUtil.VerificarContrasenia(request.Contrasenia, usuario.Contrasenia))
                {
                    IEnumerable<Menu> menus = await _empresaRepository.ListarMenuAsync(usuario.IdRol);
                    List<Menu> menus_ordenados = new List<Menu>();
                    Menu menu_guia = menus.FirstOrDefault(m => m.Id == new Guid("E1A62084-2A37-4F5F-A278-4780F1AD417A")) ?? new Menu();
                    menus_ordenados.Add(menu_guia);
                    Menu menu_encuesta = menus.FirstOrDefault(m => m.Id == new Guid("EEDE6DD2-6A7B-4D64-B1EB-3FB9B9C2106A")) ?? new Menu();
                    menus_ordenados.Add(menu_encuesta);
                    Menu menu_resumen = menus.FirstOrDefault(m => m.Id == new Guid("92A9F3D7-1B4C-4BD4-A72E-17BEA3209BBE")) ?? new Menu();
                    menus_ordenados.Add(menu_resumen);
                    Menu menu_atributos = menus.FirstOrDefault(m => m.Id == new Guid("40D119CA-9863-44FF-A8AB-C81A86FC82E1")) ?? new Menu();
                    menus_ordenados.Add(menu_atributos);
                    Menu menu_carga = menus.FirstOrDefault(m => m.Id == new Guid("001DD9A1-866E-4DF5-9E7A-0343536A6035")) ?? new Menu();
                    menus_ordenados.Add(menu_carga);
                    Menu menu_usuarios = menus.FirstOrDefault(m => m.Id == new Guid("0059FF01-7E95-474C-B3C0-373B053BBA80")) ?? new Menu();
                    menus_ordenados.Add(menu_usuarios);
                    Menu menu_descarga = menus.FirstOrDefault(m => m.Id == new Guid("12B03ED3-1DEB-4F68-8E7F-748B415F5481")) ?? new Menu();
                    menus_ordenados.Add(menu_descarga);
                    Menu menu_alerta = menus.FirstOrDefault(m => m.Id == new Guid("52A8B372-7A84-4903-B169-A23457EA6E2D")) ?? new Menu();
                    menus_ordenados.Add(menu_alerta);
                    IEnumerable<Area> areas = new List<Area>();
                    IEnumerable<Concesionario> concesionarios = new List<Concesionario>();
                    IEnumerable<Localidad> locales = new List<Localidad>();
                    IEnumerable<Marca> marcas = new List<Marca>();
                    IEnumerable<Empresa> empresas = new List<Empresa>();
                    if (usuario.IdRol == new Guid("C9949BB6-392E-4733-B8D3-A4FC31DCACC2"))
                    {
                        areas = await _empresaRepository.ListarAreasAsync(usuario.Id);
                        locales = await _empresaRepository.ListarLocalidadesAsync(usuario.Id);
                        concesionarios = await _empresaRepository.ListarConcesionariosAsync(usuario.Id);
                    }
                    if (usuario.IdRol == new Guid("9D994231-038F-4F6B-AF68-FE3D2A88D3E6"))
                    {
                        locales = await _empresaRepository.ListarLocalidadesAsync(usuario.Id);
                        concesionarios = await _empresaRepository.ListarConcesionariosAsync(usuario.Id);
                    }
                    if (usuario.IdRol == new Guid("E3C97739-05DB-45DC-8801-81104C8FC461"))
                    {
                        concesionarios = await _empresaRepository.ListarConcesionariosAsync(usuario.Id);
                    }
                    if (usuario.IdRol == new Guid("56596CBB-B507-44DB-8C73-1E699533A507"))
                    {
                        marcas = await _empresaRepository.ListarMarcasAsync(usuario.Id);
                    }
                    if (usuario.IdRol == new Guid("B5A12C18-6AA5-4AA7-ADAD-907A1BD4F16C"))
                    {
                        empresas = await _empresaRepository.ListarEmpresasAsync(usuario.Id);
                    }
                    AutorizacionResponse autorizacion = new AutorizacionResponse(usuario)
                    {
                        Menus = menus_ordenados
                            .Select(m => new MenuResponse(m))
                            .ToList(),
                        Areas = areas
                            .Select(a => new AreaResponse(a))
                            .ToList(),
                        Concesionarios = concesionarios
                            .Select(c => new ConcesionarioResponse(c))
                            .ToList(),
                        Localidades = locales
                            .Select(l => new LocalidadResponse(l))
                            .ToList(),
                        Empresas = empresas
                            .Select(e => new EmpresaResponse(e))
                            .ToList(),
                        Marcas = marcas
                            .Select(m => new MarcaResponse(m))
                            .ToList()
                    };
                    return autorizacion;
                }
                else
                {
                    throw new Exception("Contraseña incorrecta.");
                }
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<ListResponse<UsuarioResponse>> ListarAsync(ListUsuarioRequest request)
        {
            try
            {
                int total = 0;
                IEnumerable<Usuario> listacompleta = await _usuarioRepository.ListarAsync(request);
                total = listacompleta.Count();
                IEnumerable<Usuario> listarespuesta = listacompleta.Skip((request.Pagina - 1) * request.TamanioPagina).Take(request.TamanioPagina);
                return new ListResponse<UsuarioResponse>()
                {
                    Lista = listarespuesta.Select(u => new UsuarioResponse(u)).ToList(),
                    Pagina = request.Pagina,
                    Total =  total,
                };
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<List<MenuResponse>> ListarMenuAsync()
        {
            IEnumerable<Menu> menus = await _empresaRepository.ListarMenuAsync();
            List<Menu> menus_ordenados = new List<Menu>();
            Menu menu_guia = menus.FirstOrDefault(m => m.Id == new Guid("E1A62084-2A37-4F5F-A278-4780F1AD417A")) ?? new Menu();
            menus_ordenados.Add(menu_guia);
            Menu menu_encuesta = menus.FirstOrDefault(m => m.Id == new Guid("EEDE6DD2-6A7B-4D64-B1EB-3FB9B9C2106A")) ?? new Menu();
            menus_ordenados.Add(menu_encuesta);
            Menu menu_resumen = menus.FirstOrDefault(m => m.Id == new Guid("92A9F3D7-1B4C-4BD4-A72E-17BEA3209BBE")) ?? new Menu();
            menus_ordenados.Add(menu_resumen);
            Menu menu_atributos = menus.FirstOrDefault(m => m.Id == new Guid("40D119CA-9863-44FF-A8AB-C81A86FC82E1")) ?? new Menu();
            menus_ordenados.Add(menu_atributos);
            Menu menu_carga = menus.FirstOrDefault(m => m.Id == new Guid("001DD9A1-866E-4DF5-9E7A-0343536A6035")) ?? new Menu();
            menus_ordenados.Add(menu_carga);
            Menu menu_usuarios = menus.FirstOrDefault(m => m.Id == new Guid("0059FF01-7E95-474C-B3C0-373B053BBA80")) ?? new Menu();
            menus_ordenados.Add(menu_usuarios);
            Menu menu_descarga = menus.FirstOrDefault(m => m.Id == new Guid("12B03ED3-1DEB-4F68-8E7F-748B415F5481")) ?? new Menu();
            menus_ordenados.Add(menu_descarga);
            Menu menu_alerta = menus.FirstOrDefault(m => m.Id == new Guid("52A8B372-7A84-4903-B169-A23457EA6E2D")) ?? new Menu();
            menus_ordenados.Add(menu_alerta);
            return menus_ordenados
                .Select(m => new MenuResponse(m))
                .ToList();
        }

        public async Task ModificarAsync(UpdateUsuarioRequest request)
        {
            try
            {
                if (request == null)
                {
                    throw new Exception("El usuario no puede estar vacío.");
                }
                await _usuarioRepository.ModificarAsync(request);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<AutorizacionResponse> ObtenerDatosUsuarioAsync(Guid idUsuario)
        {
            try
            {
                Usuario? usuario = await _usuarioRepository.BuscarAsync(idUsuario);
                if (usuario == null)
                {
                    throw new Exception("No se encontró el usuario.");
                }
                await _usuarioRepository.RegistrarUltimaSesionAsync(usuario.Id);
                usuario = await _usuarioRepository.BuscarAsync(idUsuario) ?? new Usuario();
                IEnumerable<Menu> menus = await _empresaRepository.ListarMenuAsync(usuario.IdRol);
                List<Menu> menus_ordenados = new List<Menu>();
                Menu menu_guia = menus.FirstOrDefault(m => m.Id == new Guid("E1A62084-2A37-4F5F-A278-4780F1AD417A")) ?? new Menu();
                menus_ordenados.Add(menu_guia);
                Menu menu_encuesta = menus.FirstOrDefault(m => m.Id == new Guid("EEDE6DD2-6A7B-4D64-B1EB-3FB9B9C2106A")) ?? new Menu();
                menus_ordenados.Add(menu_encuesta);
                Menu menu_resumen = menus.FirstOrDefault(m => m.Id == new Guid("92A9F3D7-1B4C-4BD4-A72E-17BEA3209BBE")) ?? new Menu();
                menus_ordenados.Add(menu_resumen);
                Menu menu_atributos = menus.FirstOrDefault(m => m.Id == new Guid("40D119CA-9863-44FF-A8AB-C81A86FC82E1")) ?? new Menu();
                menus_ordenados.Add(menu_atributos);
                Menu menu_carga = menus.FirstOrDefault(m => m.Id == new Guid("001DD9A1-866E-4DF5-9E7A-0343536A6035")) ?? new Menu();
                menus_ordenados.Add(menu_carga);
                Menu menu_usuarios = menus.FirstOrDefault(m => m.Id == new Guid("0059FF01-7E95-474C-B3C0-373B053BBA80")) ?? new Menu();
                menus_ordenados.Add(menu_usuarios);
                Menu menu_descarga = menus.FirstOrDefault(m => m.Id == new Guid("12B03ED3-1DEB-4F68-8E7F-748B415F5481")) ?? new Menu();
                menus_ordenados.Add(menu_descarga);
                Menu menu_alerta = menus.FirstOrDefault(m => m.Id == new Guid("52A8B372-7A84-4903-B169-A23457EA6E2D")) ?? new Menu();
                menus_ordenados.Add(menu_alerta);
                IEnumerable<Area> areas = new List<Area>();
                IEnumerable<Concesionario> concesionarios = new List<Concesionario>();
                IEnumerable<Localidad> locales = new List<Localidad>();
                IEnumerable<Marca> marcas = new List<Marca>();
                IEnumerable<Empresa> empresas = new List<Empresa>();
                if (usuario.IdRol == new Guid("C9949BB6-392E-4733-B8D3-A4FC31DCACC2"))
                {
                    areas = await _empresaRepository.ListarAreasAsync(usuario.Id);
                    locales = await _empresaRepository.ListarLocalidadesAsync(usuario.Id);
                    concesionarios = await _empresaRepository.ListarConcesionariosAsync(usuario.Id);
                }
                if (usuario.IdRol == new Guid("9D994231-038F-4F6B-AF68-FE3D2A88D3E6"))
                {
                    locales = await _empresaRepository.ListarLocalidadesAsync(usuario.Id);
                    concesionarios = await _empresaRepository.ListarConcesionariosAsync(usuario.Id);
                }
                if (usuario.IdRol == new Guid("E3C97739-05DB-45DC-8801-81104C8FC461"))
                {
                    concesionarios = await _empresaRepository.ListarConcesionariosAsync(usuario.Id);
                }
                if (usuario.IdRol == new Guid("56596CBB-B507-44DB-8C73-1E699533A507"))
                {
                    marcas = await _empresaRepository.ListarMarcasAsync(usuario.Id);
                }
                if (usuario.IdRol == new Guid("B5A12C18-6AA5-4AA7-ADAD-907A1BD4F16C"))
                {
                    empresas = await _empresaRepository.ListarEmpresasAsync(usuario.Id);
                }
                AutorizacionResponse autorizacion = new AutorizacionResponse(usuario)
                {
                    Menus = menus_ordenados
                        .Select(m => new MenuResponse(m))
                        .ToList(),
                    Areas = areas
                        .Select(a => new AreaResponse(a))
                        .ToList(),
                    Localidades = locales
                        .Select(l => new LocalidadResponse(l))
                        .ToList(),
                    Concesionarios = concesionarios
                        .Select(c => new ConcesionarioResponse(c))
                        .ToList(),
                    Empresas = empresas
                        .Select(e => new EmpresaResponse(e))
                        .ToList(),
                    Marcas = marcas
                        .Select(m => new MarcaResponse(m))
                        .ToList()
                };
                return autorizacion;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task RegistrarUltimaSesionAsync(Guid id)
        {
            try
            {
                await _usuarioRepository.RegistrarUltimaSesionAsync(id);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<(Usuario usuario, string sessionId, string codigo)> ValidarCredencialesAsync(AutorizacionRequest request)
        {
            if (string.IsNullOrEmpty(request.UsuarioCorreo))
                throw new Exception("Tiene que ingresar el usuario o correo.");
            Usuario? usuario = await _usuarioRepository.BuscarAsync(request.UsuarioCorreo);
            if (usuario == null)
                throw new Exception("No se encontró el usuario.");
            if (string.IsNullOrEmpty(request.Contrasenia)
                || !_contraseniaUtil.VerificarContrasenia(request.Contrasenia, usuario.Contrasenia))
                throw new Exception("Contraseña incorrecta.");
            var resultado = _dobleFactorService.GenerarCodigo(usuario.Id);
            string sessionId = resultado.sessionId;
            string codigo = resultado.codigo;
            return (usuario, sessionId, codigo);
        }
    }
}
