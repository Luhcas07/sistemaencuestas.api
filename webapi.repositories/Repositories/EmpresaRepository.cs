using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using System.Text.Json;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.utils.Interfaces;

namespace webapi.repositories.Repositories
{
    public class EmpresaRepository(IDbContextFactory<DataBaseContext> contextFactory, ILogger<EmpresaRepository> logger, ISesionUtil sesionUtil) : IEmpresaRepository
    {
        private readonly IDbContextFactory<DataBaseContext> _contextFactory = contextFactory;

        private readonly ILogger<EmpresaRepository> _logger = logger;

        private readonly ISesionUtil _sesionUtil = sesionUtil;

        public async Task<IEnumerable<Area>> ListarAreasAsync(ListAreaRequest request)
        {
            Guid idusuario = _sesionUtil.UsuarioSesion();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            MarcaEstudio? marcaestudio = await _context.MarcaEstudio
                .Include(me => me.IdArea)
                .FirstOrDefaultAsync(me => me.IdMarca == request.IdMarca && me.IdEstudio == request.IdEstudio);
            if(marcaestudio == null)
            {
                throw new Exception("Relación entre marca y estudio no encontrada.");
            }
            IQueryable<Area> query = _context.Area
                .Where(a => a.UsuarioArea.Select(ua => ua.IdUsuario).Contains(idusuario)
                    && marcaestudio.IdArea.Select(a => a.Id).Contains(a.Id)
            );
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<Concesionario>> ListarConcesionariosAsync(ListConcesionarioRequest request)
        {
            Guid idusuario = _sesionUtil.UsuarioSesion();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            MarcaEstudio? marcaestudio = await _context.MarcaEstudio
                .Include(me => me.IdArea)
                .FirstOrDefaultAsync(me => me.IdMarca == request.IdMarca && me.IdEstudio == request.IdEstudio);
            if (marcaestudio == null)
            {
                throw new Exception("Relación entre marca y estudio no encontrada.");
            }
            if(!marcaestudio.IdArea.Select(a => a.Id).Contains(request.IdArea))
            {
                throw new Exception("Relación entre marca, estudio y area no encontrada.");
            }
            IQueryable<Concesionario> query = _context.Concesionario
                .Where(c => c.IdMarca.Equals(request.IdMarca) 
                && c.UsuarioConcesionario.Select(uc => uc.IdUsuario).Contains(idusuario)
            );
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<Estudio>> ListarEstudiosAsync(ListEstudioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Estudio> query = _context.Estudio
                .Where(e => e.MarcaEstudio.Select(me => me.IdMarca).Contains(request.IdMarca));
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<Marca>> ListarMarcasAsync(ListMarcaRequest request)
        {
            Guid idusuario = _sesionUtil.UsuarioSesion();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Marca> query = _context.Marca
                .Where(m => m.UsuarioMarca.Select(um => um.IdUsuario).Contains(idusuario)
                        && m.IdEmpresa == request.IdEmpresa);
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<Localidad>> ListarLocalidadesAsync(ListLocalidadRequest request)
        {
            Guid idusuario = _sesionUtil.UsuarioSesion();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            MarcaEstudio? marcaestudio = await _context.MarcaEstudio
                .Include(me => me.IdArea)
                .FirstOrDefaultAsync(me => me.IdMarca == request.IdMarca && me.IdEstudio == request.IdEstudio);
            if (marcaestudio == null)
            {
                throw new Exception("Relación entre marca y estudio no encontrada.");
            }
            if (!marcaestudio.IdArea.Select(a => a.Id).Contains(request.IdArea))
            {
                throw new Exception("Relación entre marca, estudio y area no encontrada.");
            }
            IQueryable<Localidad> query = _context.Localidad
                .Include(l => l.IdConcesionarioNavigation)
                .Include(l => l.IdRegionNavigation)
                .Where(l => l.IdConcesionarioNavigation.IdMarca.Equals(request.IdMarca)
                && (!request.IdConcesionario.HasValue || l.IdConcesionario.Equals(request.IdConcesionario))
                && l.UsuarioLocalidad.Select(ul => ul.IdUsuario).Contains(idusuario)
            );
            return await query.ToListAsync();
        }

        public async Task<Marca?> BuscarMarcaAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Marca.FirstOrDefaultAsync(m => m.Id == id);
        }

        public async Task<Estudio?> BuscarEstudioAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Estudio.FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<Area?> BuscarAreaAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Area.FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<Concesionario?> BuscarConcesionarioAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Concesionario
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Localidad?> BuscarLocalAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Localidad
                .Include(l => l.IdConcesionarioNavigation)
                .Include(l => l.IdRegionNavigation)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Concesionario?> BuscarConcesionarioAsync(string buscar)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Concesionario.FirstOrDefaultAsync(c => c.Nombre == buscar);
        }

        public async Task<IEnumerable<Region>> ListarRegionesAsync()
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Region.ToListAsync();
        }

        public async Task<Region?> BuscarRegionAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Region.FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<IEnumerable<EstadoAtencion>> ListarEstadosAtencionAsync()
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.EstadoAtencion.ToListAsync();
        }

        public async Task<EstadoAtencion?> BuscarEstadoAtencionAsync(int id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.EstadoAtencion.FirstOrDefaultAsync(ea => ea.Id == id);
        }

        public async Task<IEnumerable<Rol>> ListarRolesAsync()
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Rol.ToListAsync();
        }

        public async Task<Cuestionario?> BuscarCuestionarioAsync(ListCuestionarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Cuestionario
                .FirstOrDefaultAsync(c => c.IdMarca == request.IdMarca
                    && c.IdEstudio == request.IdEstudio    
                    && c.IdArea == request.IdArea
                    && c.FechaUsoInicio <= DateTime.UtcNow
                    && (!c.FechaUsoFin.HasValue || c.FechaUsoFin.Value >= DateTime.UtcNow)
                    && c.Estado
            );
        }

        public async Task<IEnumerable<Pregunta>> ListarPreguntasAsync(int id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await  _context.Pregunta
                .Include(r => r.IdTipoPreguntaNavigation)
                .Where(r => r.IdCuestionario == id)
                .ToListAsync();
        }

        public async Task<CondicionPregunta?> BuscarCondicionAsync(int idpregunta)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.CondicionPregunta
                .FirstOrDefaultAsync(cp => cp.IdPregunta == idpregunta);
        }

        public async Task<IEnumerable<Menu>> ListarMenuAsync()
        {
            Guid idusuario = _sesionUtil.UsuarioSesion();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            Usuario? usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Id == idusuario);
            if(usuario == null)
            {
                throw new Exception("Usuario no encontrado.");
            }
            return await _context.RolMenu
                .Include(rm => rm.IdMenuNavigation)
                .Where(rm => rm.IdRol == usuario.IdRol)
                .Select(rm => rm.IdMenuNavigation)
                .ToListAsync();

        }

        public async Task<IEnumerable<Menu>> ListarMenuAsync(Guid idrol)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.RolMenu
                .Include(rm => rm.IdMenuNavigation)
                .Where(rm => rm.IdRol == idrol)
                .Select(rm => rm.IdMenuNavigation)
                .ToListAsync();
        }

        public async Task<Dictionary<string, Concesionario>> BuscarConcesionariosAsync(List<string> concesionarios)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Concesionario
                .Where(c => concesionarios.Contains(c.Nombre))
                .ToDictionaryAsync(c => c.Nombre);
        }

        public async Task<Dictionary<string, Localidad>> BuscarLocalesAsync(List<string> codigos)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Localidad
                .Where(l => codigos.Contains(l.Codigo))
                .ToDictionaryAsync(l => l.Codigo);
        }

        public async Task<IEnumerable<Marca>> ListarMarcasAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioMarca
                .Include(um => um.IdMarcaNavigation)
                .Where(um => um.IdUsuario == idusuario)
                .Select(um => um.IdMarcaNavigation)
                .ToListAsync();
        }

        public async Task<IEnumerable<Area>> ListarAreasAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioArea
                .Include(ua => ua.IdAreaNavigation)
                .Where(ua => ua.IdUsuario == idusuario)
                .Select(ua => ua.IdAreaNavigation)
                .ToListAsync();
        }

        public async Task<IEnumerable<Concesionario>> ListarConcesionariosAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioConcesionario
                .Include(uc => uc.IdConcesionarioNavigation)
                .Where(uc => uc.IdUsuario == idusuario)
                .Select(uc => uc.IdConcesionarioNavigation)
                .ToListAsync();
        }

        public async Task<IEnumerable<Empresa>> ListarEmpresasAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioMarca
                .Include(uc => uc.IdMarcaNavigation)
                .Include(uc => uc.IdMarcaNavigation.IdEmpresaNavigation)
                .Where(uc => uc.IdUsuario == idusuario)
                .Select(uc => uc.IdMarcaNavigation.IdEmpresaNavigation)
                .ToListAsync();
        }

        public async Task<IEnumerable<Localidad>> ListarLocalidadesAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioLocalidad
                .Include(uc => uc.IdLocalidadNavigation)
                .Where(uc => uc.IdUsuario == idusuario)
                .Select(uc => uc.IdLocalidadNavigation)
                .ToListAsync();
        }
    }
}
