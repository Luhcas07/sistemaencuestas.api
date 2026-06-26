using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using webapi.entities.Dtos.Requests.Usuario;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.utils.Interfaces;

namespace webapi.repositories.Repositories
{
    public class UsuarioRepository(IDbContextFactory<DataBaseContext> contextFactory, ILogger<AtencionRepository> logger, IContraseniaCodificarUtil contrseniaUtil) : IUsuarioRepository
    {
        private readonly IDbContextFactory<DataBaseContext> _contextFactory = contextFactory;

        private readonly ILogger<AtencionRepository> _logger = logger;

        private readonly IContraseniaCodificarUtil _contrseniaUtil = contrseniaUtil;

        public async Task AgregarAsync(AddUsuarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                Rol? rol = null;
                try
                {
                    rol = await _context.Rol.FirstOrDefaultAsync(r => r.Id == request.IdRol);
                    if (rol == null)
                    {
                        throw new Exception($"Rol {request.IdRol} no encontrado.");
                    }
                    if (string.IsNullOrEmpty(request.NombreUsuario))
                    {
                        throw new Exception("El campo de nombre de usuario no puede estar vacío.");
                    }
                    if (string.IsNullOrEmpty(request.Correo))
                    {
                        throw new Exception("El correo no puede estar vacía.");
                    }
                    if (string.IsNullOrEmpty(request.Contrasenia))
                    {
                        throw new Exception("La contraseña no puede estar vacía.");
                    }
                    if (string.IsNullOrEmpty(request.PrimerNombre))
                    {
                        throw new Exception("El primer nombre no puede estar vacía.");
                    }
                    if (string.IsNullOrEmpty(request.ApellidoPaterno))
                    {
                        throw new Exception("El apellido paterno no puede estar vacía.");
                    }
                    Usuario usuario = new Usuario()
                    {
                        IdRol = rol.Id,
                        NombreUsuario = request.NombreUsuario,
                        Correo = request.Correo,
                        Contrasenia = _contrseniaUtil.CodificarContrasenia(request.Contrasenia),
                        PrimerNombre = request.PrimerNombre,
                        SegundoNombre = request.SegundoNombre,
                        ApellidoPaterno = request.ApellidoPaterno,
                        ApellidoMaterno = request.ApellidoMaterno,
                        Estado = true
                    };
                    await _context.Usuario.AddAsync(usuario);
                    await _context.SaveChangesAsync();
                    var (marcas, areas, concesionarios, locales) = await ObtenerAsignacionesPorRol(
                        _context,
                        rol.Id,
                        usuario.Id,
                        request.MarcaAsignada,
                        request.AreaAsignada,
                        request.ConcesionarioAsignado,
                        request.LocalAsignado
                    );
                    await _context.UsuarioMarca.AddRangeAsync(marcas);
                    await _context.UsuarioArea.AddRangeAsync(areas);
                    await _context.UsuarioConcesionario.AddRangeAsync(concesionarios);
                    await _context.UsuarioLocalidad.AddRangeAsync(locales);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                finally
                {
                    rol = null;
                }
            }
        }

        public async Task<IEnumerable<Area>> BuscarAreasAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioArea
                .Include(ua => ua.IdAreaNavigation)
                .Where(ua => ua.IdUsuario == idusuario)
                .Select(ua => ua.IdAreaNavigation)
                .ToListAsync();
        }

        public async Task<Usuario?> BuscarAsync(string usuariocorreo)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Usuario
                .Include(u => u.IdRolNavigation)
                .Include(u => u.UsuarioMarca)
                .Include(u => u.UsuarioArea)
                .Include(u => u.UsuarioConcesionario)
                .FirstOrDefaultAsync(u => u.Correo == usuariocorreo);
        }

        public async Task<Usuario?> BuscarAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Usuario
                .Include(u => u.IdRolNavigation)
                .Include(u => u.UsuarioMarca)
                .Include(u => u.UsuarioArea)
                .Include(u => u.UsuarioConcesionario)
                .FirstOrDefaultAsync(u => u.Id == idusuario);
        }

        public async Task<IEnumerable<Concesionario>> BuscarConcesionariosAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioConcesionario
                .Include(uc => uc.IdConcesionarioNavigation)
                .Where(uc => uc.IdUsuario == idusuario)
                .Select(uc => uc.IdConcesionarioNavigation)
                .ToListAsync();
        }

        public async Task<IEnumerable<Marca>> BuscarMarcasAsync(Guid idusuario)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.UsuarioMarca
                .Include(um => um.IdMarcaNavigation)
                .Where(um => um.IdUsuario == idusuario)
                .Select(um => um.IdMarcaNavigation)
                .ToListAsync();
        }

        public async Task CambiarContraseniaAsync(CambiarContraseniaRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                Usuario? usuario = null;
                try
                {
                    usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Id == request.IdUsuario);
                    if (usuario == null)
                    {
                        throw new Exception("Usuario no encontrado.");
                    }
                    if (!string.IsNullOrEmpty(request.ContraseniaActual) && _contrseniaUtil.VerificarContrasenia(request.ContraseniaActual, usuario.Contrasenia))
                    {
                        if (!string.IsNullOrEmpty(request.ContraseniaNueva))
                        {
                            usuario.Contrasenia = _contrseniaUtil.CodificarContrasenia(request.ContraseniaNueva);
                        }
                        else
                        {
                            throw new Exception("La contraseña nueva no puede estar vacía.");
                        }
                    }
                    else
                    {
                        throw new Exception("La contraseña actual no coincide.");
                    }
                    _context.Usuario.Update(usuario);
                    await transaction.CommitAsync();
                }
                catch (DbUpdateException ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                finally
                {
                    usuario = null;
                }
            }
        }

        public async Task CambiarEstadoAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                Usuario? usuario = null;
                try
                {
                    usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Id == id);
                    if (usuario == null)
                    {
                        throw new Exception("Usuario no encontrado.");
                    }
                    usuario.Estado = !usuario.Estado;
                    _context.Usuario.Update(usuario);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (DbUpdateException ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                finally
                {
                    usuario = null;
                }
            }
        }

        public async Task<IEnumerable<Usuario>> ListarAsync(ListUsuarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Usuario> query = _context.Usuario
                                        .Include(u => u.IdRolNavigation)
                                        .Include(u => u.UsuarioMarca)
                                        .Include(u => u.UsuarioArea)
                                        .Include(u => u.UsuarioConcesionario);
            if (request.Estado.HasValue)
            {
                query = query.Where(u => u.Estado == request.Estado.Value);
            }
            if (request.IdRol.HasValue)
            {
                query = query.Where(u => u.IdRol == request.IdRol.Value);
            }
            if (request.Marcas != null && request.Marcas.Any())
            {
                query = query.Where(u => u.UsuarioMarca
                                        .Any(um => request.Marcas.Contains(um.IdMarca))
                                    );
            }
            if (request.Areas != null && request.Areas.Any())
            {
                query = query.Where(u => u.UsuarioArea
                                        .Any(ua => request.Areas.Contains(ua.IdArea))
                                    );
            }
            if (request.Concesionarios != null && request.Concesionarios.Any())
            {
                query = query.Where(u => u.UsuarioConcesionario
                                        .Any(uc => request.Concesionarios.Contains(uc.IdConcesionario))
                                    );
            }
            if (request.Locales != null && request.Locales.Any())
            {
                query = query.Where(u => u.UsuarioLocalidad
                                        .Any(uc => request.Locales.Contains(uc.IdLocalidad))
                                    );
            }
            return await query.ToListAsync();
        }

        public async Task ModificarAsync(UpdateUsuarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                Rol? rol = null;
                Usuario? usuario = null;
                IEnumerable<UsuarioMarca>? marcas_actuales = null;
                IEnumerable<UsuarioArea>? areas_actuales = null;
                IEnumerable<UsuarioConcesionario>? concesionarios_actuales = null;
                IEnumerable<UsuarioLocalidad>? locales_actuales = null;
                try
                {
                    usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Id == request.Id);
                    if (usuario == null)
                    {
                        throw new Exception($"Usuario {request.Id} no encontrado.");
                    }
                    rol = await _context.Rol.FirstOrDefaultAsync(r => r.Id == request.IdRol);
                    if (rol == null)
                    {
                        throw new Exception($"Rol {request.IdRol} no encontrado.");
                    }
                    usuario.IdRol = rol.Id;
                    if (!string.IsNullOrEmpty(request.NombreUsuario))
                    {
                        usuario.NombreUsuario = request.NombreUsuario;
                    }
                    if (!string.IsNullOrEmpty(request.Correo))
                    {
                        usuario.Correo = request.Correo;
                    }
                    if (!string.IsNullOrEmpty(request.PrimerNombre))
                    {
                        usuario.PrimerNombre = request.PrimerNombre;
                    }
                    if (!string.IsNullOrEmpty(request.SegundoNombre))
                    {
                        usuario.SegundoNombre = request.SegundoNombre;
                    }
                    if (!string.IsNullOrEmpty(request.ApellidoPaterno))
                    {
                        usuario.ApellidoPaterno = request.ApellidoPaterno;
                    }
                    if (!string.IsNullOrEmpty(request.ApellidoMaterno))
                    {
                        usuario.ApellidoMaterno = request.ApellidoMaterno;
                    }
                    _context.Usuario.Update(usuario);
                    await _context.SaveChangesAsync();
                    var (marcas, areas, concesionarios, locales) = await ObtenerAsignacionesPorRol(
                        _context,
                        rol.Id,
                        usuario.Id,
                        request.MarcaAsignada,
                        request.AreaAsignada,
                        request.ConcesionarioAsignado,
                        request.LocalAsignado
                    );
                    marcas_actuales = await _context.UsuarioMarca
                        .Where(um => um.IdUsuario == usuario.Id)
                        .ToListAsync();
                    areas_actuales = await _context.UsuarioArea
                        .Where(ua => ua.IdUsuario == usuario.Id)
                        .ToListAsync();
                    concesionarios_actuales = await _context.UsuarioConcesionario
                        .Where(uc => uc.IdUsuario == usuario.Id)
                        .ToListAsync();
                    locales_actuales = await _context.UsuarioLocalidad
                        .Where(uc => uc.IdUsuario == usuario.Id)
                        .ToListAsync();
                    _context.UsuarioMarca.RemoveRange(marcas_actuales);
                    await _context.UsuarioMarca.AddRangeAsync(marcas);
                    _context.UsuarioArea.RemoveRange(areas_actuales);
                    await _context.UsuarioArea.AddRangeAsync(areas);
                    _context.UsuarioConcesionario.RemoveRange(concesionarios_actuales);
                    await _context.UsuarioConcesionario.AddRangeAsync(concesionarios);
                    _context.UsuarioLocalidad.RemoveRange(locales_actuales);
                    await _context.UsuarioLocalidad.AddRangeAsync(locales);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                finally
                {
                    rol = null;
                    marcas_actuales = null;
                    areas_actuales = null;
                    concesionarios_actuales = null;
                    locales_actuales = null;
                }
            }
        }

        public async Task RegistrarUltimaSesionAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                Usuario? usuario = null;
                try
                {
                    usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Id == id);
                    if (usuario == null)
                    {
                        throw new Exception("Usuario no encontrado.");
                    }
                    usuario.UltimaSesion = DateTime.UtcNow;
                    _context.Usuario.Update(usuario);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (DbUpdateException ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
                finally
                {
                    usuario = null;
                }
            }
        }

        #region Métodos privados

        private async Task<(IEnumerable<UsuarioMarca>, IEnumerable<UsuarioArea>, IEnumerable<UsuarioConcesionario>, IEnumerable<UsuarioLocalidad>)> ObtenerAsignacionesPorRol(DataBaseContext _context, Guid idrol, Guid idusuario, Guid? idmarca, Guid? idarea, Guid? idconcesionario, Guid? idlocalidad)
        {
            IEnumerable<UsuarioMarca>? marcas = null;
            IEnumerable<UsuarioArea>? areas = null;
            IEnumerable<UsuarioConcesionario>? concesionarios = null;
            IEnumerable<UsuarioLocalidad>? locales = null;
            List<Guid> roles_acceso_total = [new Guid("7D852CAA-6D86-4BAA-A696-A1372910D3EC"),
                        new Guid("B5A12C18-6AA5-4AA7-ADAD-907A1BD4F16C"),
                        new Guid("E9191FC3-2E99-44BF-82CF-96A598E6CC21")];
            if (roles_acceso_total.Contains(idrol))
            {
                marcas = await _context.Marca
                    .Select(m => new UsuarioMarca()
                    {
                        IdMarca = m.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
                areas = await _context.Area
                    .Select(a => new UsuarioArea()
                    {
                        IdArea = a.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
                concesionarios = await _context.Concesionario
                    .Select(c => new UsuarioConcesionario()
                    {
                        IdConcesionario = c.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
                locales = await _context.Localidad
                    .Select(l => new UsuarioLocalidad()
                    {
                        IdLocalidad = l.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
            }
            else if (idrol == new Guid("56596CBB-B507-44DB-8C73-1E699533A507"))
            {
                Marca? marca = await _context.Marca.FirstOrDefaultAsync(m => m.Id == idmarca);
                if (marca == null)
                {
                    throw new Exception("No existe la marca que quiere asignar al Administrador de Marca.");
                }
                marcas = [
                    new UsuarioMarca(){
                                IdMarca = marca.Id,
                                IdUsuario= idusuario,
                                Asignado = true
                            }
                ];
                areas = await _context.Area
                    .Select(a => new UsuarioArea()
                    {
                        IdArea = a.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
                concesionarios = await _context.Concesionario
                    .Where(c => c.IdMarca == marca.Id)
                    .Select(c => new UsuarioConcesionario()
                    {
                        IdConcesionario = c.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
                locales = await _context.Localidad
                    .Include(l => l.IdConcesionarioNavigation)
                    .Where(l => l.IdConcesionarioNavigation.IdMarca == marca.Id)
                    .Select(l => new UsuarioLocalidad()
                    {
                        IdLocalidad = l.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
            }
            else if (idrol == new Guid("E3C97739-05DB-45DC-8801-81104C8FC461"))
            {
                Marca? marca = await _context.Marca.FirstOrDefaultAsync(m => m.Id == idmarca);
                if (marca == null)
                {
                    throw new Exception("No existe la marca que quiere asignar al Administrador de Concesionario.");
                }
                marcas = [
                    new UsuarioMarca(){
                                IdMarca = marca.Id,
                                IdUsuario= idusuario,
                                Asignado = true
                            }
                ];
                areas = await _context.Area
                    .Select(a => new UsuarioArea()
                    {
                        IdArea = a.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
                Concesionario? concesionario = await _context.Concesionario.FirstOrDefaultAsync(c => c.Id == idconcesionario);
                if (concesionario == null)
                {
                    throw new Exception("No existe el concesionario que quiere asignar al Administrador de Concesionario.");
                }
                concesionarios = [
                    new UsuarioConcesionario(){
                                IdConcesionario = concesionario.Id,
                                IdUsuario = idusuario,
                                Asignado = true
                            }
                ];
                locales = await _context.Localidad
                    .Where(l => l.IdConcesionario == concesionario.Id)
                    .Select(l => new UsuarioLocalidad()
                    {
                        IdLocalidad = l.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
            }
            else if (idrol == new Guid("9D994231-038F-4F6B-AF68-FE3D2A88D3E6"))
            {
                Marca? marca = await _context.Marca.FirstOrDefaultAsync(m => m.Id == idmarca);
                if (marca == null)
                {
                    throw new Exception("No existe la marca que quiere asignar al Administrador de Concesionario.");
                }
                marcas = [
                    new UsuarioMarca(){
                                IdMarca = marca.Id,
                                IdUsuario= idusuario,
                                Asignado = true
                            }
                ];
                areas = await _context.Area
                    .Select(a => new UsuarioArea()
                    {
                        IdArea = a.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    })
                    .ToListAsync();
                Concesionario? concesionario = await _context.Concesionario.FirstOrDefaultAsync(c => c.Id == idconcesionario);
                if (concesionario == null)
                {
                    throw new Exception("No existe el concesionario que quiere asignar al Administrador de Local.");
                }
                concesionarios = [
                    new UsuarioConcesionario(){
                                IdConcesionario = concesionario.Id,
                                IdUsuario = idusuario,
                                Asignado = true
                            }
                ];
                Localidad? local = await _context.Localidad.FirstOrDefaultAsync(l => l.Id == idlocalidad && l.IdConcesionario == concesionario.Id);
                if(local == null)
                {
                    throw new Exception("No existe el local que quiere asignar al Administrador de Local.");
                }
                locales = [
                    new UsuarioLocalidad(){
                        IdLocalidad = local.Id,
                        IdUsuario = idusuario,
                        Asignado = true
                    }    
                ];
            }
            else
            {
                Marca? marca = await _context.Marca.FirstOrDefaultAsync(m => m.Id == idmarca);
                if (marca == null)
                {
                    throw new Exception("No existe la marca que quiere asignar al Gerente de Concesionario.");
                }
                marcas = [
                    new UsuarioMarca(){
                                IdMarca = marca.Id,
                                IdUsuario= idusuario,
                                Asignado = true
                            }
                ];
                Area? area = await _context.Area.FirstOrDefaultAsync(a => a.Id == idarea);
                if (area == null)
                {
                    throw new Exception("No existe el area que quiere asignar al Gerente de Concesionario.");
                }
                areas = [
                    new UsuarioArea(){
                                IdArea = area.Id,
                                IdUsuario = idusuario,
                                Asignado = true
                            }
                ];
                Concesionario? concesionario = await _context.Concesionario.FirstOrDefaultAsync(c => c.Id == idconcesionario);
                if (concesionario == null)
                {
                    throw new Exception("No existe el concesionario que quiere asignar al Gerente de Concesionario.");
                }
                concesionarios = [
                    new UsuarioConcesionario(){
                                IdConcesionario = concesionario.Id,
                                IdUsuario = idusuario,
                                Asignado = true
                            }
                ];
                Localidad? local = await _context.Localidad.FirstOrDefaultAsync(l => l.Id == idlocalidad && l.IdConcesionario == concesionario.Id);
                if (local == null)
                {
                    throw new Exception("No existe el local que quiere asignar al Administrador de Local.");
                }
                locales = [
                    new UsuarioLocalidad(){
                        IdLocalidad = local.Id,
                        IdUsuario = local.Id,
                        Asignado = true
                    }
                ];
            }
            return (
                marcas ?? Enumerable.Empty<UsuarioMarca>(),
                areas ?? Enumerable.Empty<UsuarioArea>(),
                concesionarios ?? Enumerable.Empty<UsuarioConcesionario>(),
                locales ?? Enumerable.Empty<UsuarioLocalidad>()
            );
        }

        #endregion
    }
}
