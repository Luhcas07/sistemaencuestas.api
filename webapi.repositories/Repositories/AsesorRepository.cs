using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using webapi.entities.Dtos.Requests.Asesor;
using webapi.entities.Models;
using webapi.repositories.Interfaces;

namespace webapi.repositories.Repositories
{
    public class AsesorRepository(IDbContextFactory<DataBaseContext> contextFactory, ILogger<AtencionRepository> logger) : IAsesorRepository
    {
        private readonly IDbContextFactory<DataBaseContext> _contextFactory = contextFactory;

        private readonly ILogger<AtencionRepository> _logger = logger;

        public async Task AgregarAsync(AddAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                Concesionario? concesionario = null;
                Area? area = null;
                Localidad? localidad = null;
                try
                {
                    concesionario = await _context.Concesionario.FirstOrDefaultAsync(c => c.Id == request.IdConcesionario);
                    if (concesionario == null)
                    {
                        throw new Exception("Concesionario no encontrado");
                    }
                    area = await _context.Area.FirstOrDefaultAsync(a => a.Id == request.IdArea);
                    if (area == null)
                    {
                        throw new Exception("Area no encontrada");
                    }
                    localidad = await _context.Localidad.FirstOrDefaultAsync(l => l.Id == request.IdLocalidad);
                    if (localidad == null)
                    {
                        throw new Exception("Local no encontrado");
                    }
                    Asesor asesor = new Asesor()
                    {
                        IdConcesionario = concesionario.Id,
                        IdArea = area.Id,
                        IdLocalidad = localidad.Id
                    };
                    if (!string.IsNullOrEmpty(request.Codigo))
                    {
                        asesor.Codigo = request.Codigo;
                    }
                    if (!string.IsNullOrEmpty(request.NombreCompleto))
                    {
                        asesor.NombreCompleto = request.NombreCompleto;
                    }
                    if (!string.IsNullOrEmpty(request.Dni))
                    {
                        asesor.Dni = request.Dni;
                    }
                    await _context.Asesor.AddAsync(asesor);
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
                    concesionario = null;
                    area = null;
                    localidad = null;
                }
            }
        }

        public async Task<Asesor?> BuscarAsync(string buscar)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Asesor.FirstOrDefaultAsync(a => a.Codigo == buscar || a.NombreCompleto == buscar || a.Dni == buscar);
        }

        public async Task<Asesor?> BuscarAsync(Guid id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Asesor.FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<IEnumerable<Asesor>> ListarAsync(ListAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Asesor> query = _context.Asesor
                                        .Where(a => a.IdArea == request.IdArea 
                                            && (!request.IdConcesionario.HasValue || a.IdConcesionario == request.IdConcesionario)
                                            && (!request.IdLocalidad.HasValue || a.IdLocalidad == request.IdLocalidad)
                                    );
            return await query.ToListAsync();

        }

        public async Task ModificarAsync(UpdateAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                Concesionario? concesionario = null;
                Area? area = null;
                Localidad? localidad = null;
                Asesor? asesor = null;
                try
                {
                    concesionario = await _context.Concesionario.FirstOrDefaultAsync(c => c.Id == request.IdConcesionario);
                    if (concesionario == null)
                    {
                        throw new Exception("Concesionario no encontrado");
                    }
                    area = await _context.Area.FirstOrDefaultAsync(a => a.Id == request.IdArea);
                    if (area == null)
                    {
                        throw new Exception("Area no encontrado");
                    }
                    localidad = await _context.Localidad.FirstOrDefaultAsync(l => l.Id == request.IdLocalidad);
                    if (localidad == null)
                    {
                        throw new Exception("Local no encontrado");
                    }
                    asesor = await _context.Asesor.FirstOrDefaultAsync(a => a.Id == request.Id);
                    if (asesor == null)
                    {
                        throw new Exception("Asesor no encontrado");
                    }
                    asesor.IdConcesionario = concesionario.Id;
                    asesor.IdArea = area.Id;
                    asesor.IdLocalidad = localidad.Id;
                    if (!string.IsNullOrEmpty(request.Codigo))
                    {
                        asesor.Codigo = request.Codigo;
                    }
                    if (!string.IsNullOrEmpty(request.NombreCompleto))
                    {
                        asesor.NombreCompleto = request.NombreCompleto;
                    }
                    if (!string.IsNullOrEmpty(request.Dni))
                    {
                        asesor.Dni = request.Dni;
                    }
                    _context.Asesor.Update(asesor);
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
                    concesionario = null;
                    area = null;
                    asesor = null;
                }
            }
        }
    }
}
