using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Atencion;
using webapi.entities.Models;
using webapi.repositories.Interfaces;

namespace webapi.repositories.Repositories
{
    public class AtencionRepository(IDbContextFactory<DataBaseContext> contextFactory, ILogger<AtencionRepository> logger) : IAtencionRepository
    {
        private readonly IDbContextFactory<DataBaseContext> _contextFactory = contextFactory;

        private readonly ILogger<AtencionRepository> _logger = logger;

        public async Task AgregarAsync(AddAtencionRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    Atencion atencion = new Atencion()
                    {
                        FechaCreacion = DateTime.Now
                    };
                    Marca? marca = await _context.Marca.FirstOrDefaultAsync(m => m.Id == request.IdMarca);
                    if (marca == null)
                    {
                        throw new Exception("Marca no encontrada");
                    }
                    else
                    {
                        atencion.IdMarca = request.IdMarca;
                    }
                    Estudio? estudio = await _context.Estudio.FirstOrDefaultAsync(e => e.Id == request.IdEstudio);
                    if (estudio == null)
                    {
                        throw new Exception("Estudio no encontrado");
                    }
                    else
                    {
                        atencion.IdEstudio = request.IdEstudio;
                    }
                    Area? area = await _context.Area.FirstOrDefaultAsync(a => a.Id == request.IdArea);
                    if (area == null)
                    {
                        throw new Exception("Area no encontrada");
                    }
                    else
                    {
                        atencion.IdArea = request.IdArea;
                    }
                    Concesionario? concesionario = await _context.Concesionario.FirstOrDefaultAsync(c => c.Id == request.IdConcesionario);
                    if (concesionario == null)
                    {
                        throw new Exception("Concesionario no encontrado");
                    }
                    else
                    {
                        atencion.IdConcesionario = request.IdConcesionario;
                    }
                    Localidad? localidad = await _context.Localidad.FirstOrDefaultAsync(c => c.Id == request.IdLocalidad);
                    if (localidad == null)
                    {
                        throw new Exception("Local no encontrado");
                    }
                    else
                    {
                        atencion.IdLocalidad = request.IdLocalidad;
                    }
                    Asesor? asesor = await _context.Asesor.FirstOrDefaultAsync(a => a.Id == request.IdAsesor);
                    if (asesor == null)
                    {
                        throw new Exception("Asesor no encontrado");
                    }
                    else
                    {
                        atencion.IdAsesor = request.IdAsesor;
                    }
                    if (!string.IsNullOrEmpty(request.Cliente))
                    {
                        atencion.Cliente = request.Cliente;
                    }
                    if (!string.IsNullOrEmpty(request.Contacto))
                    {
                        atencion.Contacto = request.Contacto;
                    }
                    if (!string.IsNullOrEmpty(request.Telefono1))
                    {
                        atencion.Telefono1 = request.Telefono1;
                    }
                    if (!string.IsNullOrEmpty(request.Telefono2))
                    {
                        atencion.Telefono2 = request.Telefono2;
                    }
                    if (!string.IsNullOrEmpty(request.Placa))
                    {
                        atencion.Placa = request.Placa;
                    }
                    if (!string.IsNullOrEmpty(request.Modelo))
                    {
                        atencion.Modelo = request.Modelo;
                    }
                    if (!string.IsNullOrEmpty(request.AnioFabricacion))
                    {
                        atencion.AnioFabricacion = request.AnioFabricacion;
                    }
                    if (!string.IsNullOrEmpty(request.Descripcion))
                    {
                        atencion.Descripcion = request.Descripcion;
                    }
                    if (request.TipoOt != null)
                    {
                        atencion.TipoOt = request.TipoOt;
                    }
                    if (request.TipoOt1 != null)
                    {
                        atencion.TipoOt1 = request.TipoOt1;
                    }
                    if (request.Odometro != null)
                    {
                        atencion.Odometro = request.Odometro;
                    }
                    if (!string.IsNullOrEmpty(request.NumeroOt))
                    {
                        atencion.NumeroOt = request.NumeroOt;
                    }
                    if (!string.IsNullOrEmpty(request.Serie))
                    {
                        atencion.Serie = request.Serie;
                    }
                    DateTime? fecha = null;
                    if (request.FechaApertura.HasValue)
                    {
                        atencion.FechaApertura = request.FechaApertura.Value;
                        fecha = request.FechaApertura.Value;
                    }
                    else if (area.Nombre == "Servicios")
                    {
                        throw new Exception("La fecha de apertura no puede estar vacía en servicios.");
                    }
                    if (request.FechaEntrega.HasValue)
                    {
                        atencion.FechaEntrega = request.FechaEntrega;
                        fecha = request.FechaEntrega.Value;
                    }
                    else if (area.Nombre == "Ventas")
                    {
                        throw new Exception("La fecha de entrega no puede estar vacía en ventas.");
                    }
                    if (fecha == null)
                        throw new Exception("No se pudo determinar la fecha de la atención.");
                    Cuestionario? cuestionario = await _context.Cuestionario.FirstOrDefaultAsync(c => c.IdMarca == request.IdMarca
                        && c.IdEstudio == request.IdEstudio
                        && c.IdArea == request.IdArea
                        && c.Estado
                        && c.FechaUsoInicio <= fecha
                        && (!c.FechaUsoFin.HasValue || c.FechaUsoFin >= fecha)
                    );
                    if (cuestionario == null)
                    {
                        throw new Exception("No hay un cuestionario activo para esta atención.");
                    }
                    else
                    {
                        atencion.IdCuestionario = cuestionario.Id;
                    }
                    await _context.Atencion.AddAsync(atencion);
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
            }
        }

        public async Task<Atencion?> BuscarAsync(string buscar)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Atencion.FirstOrDefaultAsync(a => a.Serie == buscar || a.NumeroOt == buscar);
        }

        public async Task<Dictionary<string, Atencion>> BuscarPorSeriesAsync(List<string> series)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            var atenciones = await _context.Atencion
                .Where(a => (a.Serie != null && series.Contains(a.Serie))
                         || (a.NumeroOt != null && series.Contains(a.NumeroOt)))
                .ToListAsync();
            var dict = new Dictionary<string, Atencion>();
            foreach (var a in atenciones)
            {
                if (a.Serie != null) dict.TryAdd(a.Serie, a);
                if (a.NumeroOt != null) dict.TryAdd(a.NumeroOt, a);
            }
            return dict;
        }

        public async Task<IEnumerable<Atencion>> ListarAsync(ListAtencionRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Atencion> query = _context.Atencion
                .Include(a => a.Encuesta)
                .Include(a => a.IdMarcaNavigation)
                .Include(a => a.IdEstudioNavigation)
                .Include(a => a.IdAreaNavigation)
                .Include(a => a.IdAsesorNavigation)
                .Include(a => a.IdLocalidadNavigation)
                .Include(a => a.IdConcesionarioNavigation)
                .Include(a => a.IdEstadoAtencionNavigation)
                .Where(a => a.IdMarca == request.IdMarca
                && a.IdEstudio == request.IdEstudio
                && a.IdArea == request.IdArea
                && ((a.IdAreaNavigation.Nombre == "Servicios" && a.FechaApertura.HasValue && a.FechaApertura.Value.Year == request.Anio) ||
                (a.IdAreaNavigation.Nombre == "Ventas" && a.FechaEntrega.HasValue && a.FechaEntrega.Value.Year == request.Anio))
            );
            if (request.Mes.HasValue)
            {
                query = query.Where(a => (a.IdAreaNavigation.Nombre == "Servicios" && a.FechaApertura.HasValue && a.FechaApertura.Value.Month == request.Mes.Value) ||
                (a.IdAreaNavigation.Nombre == "Ventas" && a.FechaEntrega.HasValue && a.FechaEntrega.Value.Month == request.Mes.Value));
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(a => a.IdConcesionario == request.IdConcesionario.Value);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(a => a.IdLocalidad == request.IdLocalidad.Value);
            }
            if (request.IdEstadoAtencion == 0)
            {
                query = query.Where(a => a.IdEstadoAtencion == null);
            }
            else if (request.IdEstadoAtencion.HasValue)
            {
                query = query.Where(a => a.IdEstadoAtencion == request.IdEstadoAtencion.Value);
            }
            if (!string.IsNullOrEmpty(request.Buscar))
            {
                query = query.Where(a => 
                    (!string.IsNullOrEmpty(a.Cliente) && a.Cliente.ToLower().Contains(request.Buscar)) ||
                    (!string.IsNullOrEmpty(a.Contacto) && a.Contacto.ToLower().Contains(request.Buscar)) ||
                    (!string.IsNullOrEmpty(a.Placa) && a.Placa.ToLower().Contains(request.Buscar)) ||
                    (a.IdAreaNavigation.Nombre == "Servicios" && !string.IsNullOrEmpty(a.NumeroOt) && a.NumeroOt.ToLower().Contains(request.Buscar)) ||
                    (a.IdAreaNavigation.Nombre == "Ventas" && !string.IsNullOrEmpty(a.Serie) && a.Serie.ToLower().Contains(request.Buscar))
                );
            }
            return await query.ToListAsync();
        }

        public async Task ModificarAsync(UpdateAtencionRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    Atencion? atencion = await _context.Atencion
                        .Include(a => a.IdAreaNavigation)
                        .FirstOrDefaultAsync(a => a.Id == request.Id);
                    if (atencion == null)
                    {
                        throw new Exception("Atención no encontrada");
                    }
                    Asesor? asesor = await _context.Asesor.FirstOrDefaultAsync(a => a.Id == request.IdAsesor);
                    if (asesor == null)
                    {
                        throw new Exception("Asesor no encontrado");
                    }
                    else
                    {
                        atencion.IdAsesor = request.IdAsesor;
                    }
                    if (!string.IsNullOrEmpty(request.Cliente))
                    {
                        atencion.Cliente = request.Cliente;
                    }
                    if (!string.IsNullOrEmpty(request.Contacto))
                    {
                        atencion.Contacto = request.Contacto;
                    }
                    if (!string.IsNullOrEmpty(request.Telefono1))
                    {
                        atencion.Telefono1 = request.Telefono1;
                    }
                    if (!string.IsNullOrEmpty(request.Telefono2))
                    {
                        atencion.Telefono2 = request.Telefono2;
                    }
                    if (!string.IsNullOrEmpty(request.Placa))
                    {
                        atencion.Placa = request.Placa;
                    }
                    if (!string.IsNullOrEmpty(request.Modelo))
                    {
                        atencion.Modelo = request.Modelo;
                    }
                    if (!string.IsNullOrEmpty(request.AnioFabricacion))
                    {
                        atencion.AnioFabricacion = request.AnioFabricacion;
                    }
                    if (!string.IsNullOrEmpty(request.Descripcion))
                    {
                        atencion.Descripcion = request.Descripcion;
                    }
                    if (request.TipoOt != null)
                    {
                        atencion.TipoOt = request.TipoOt;
                    }
                    if (request.TipoOt1 != null)
                    {
                        atencion.TipoOt1 = request.TipoOt1;
                    }
                    if (request.Odometro != null)
                    {
                        atencion.Odometro = request.Odometro;
                    }
                    if (!string.IsNullOrEmpty(request.NumeroOt))
                    {
                        atencion.NumeroOt = request.NumeroOt;
                    }
                    if (!string.IsNullOrEmpty(request.Serie))
                    {
                        atencion.Serie = request.Serie;
                    }
                    DateTime? fecha = null;
                    if (request.FechaApertura.HasValue)
                    {
                        atencion.FechaApertura = request.FechaApertura.Value;
                        fecha = request.FechaApertura.Value;
                    }
                    else if (atencion.IdAreaNavigation.Nombre == "Servicios")
                    {
                        throw new Exception("La fecha de apertura no puede estar vacía en servicios.");
                    }
                    if (request.FechaEntrega.HasValue)
                    {
                        atencion.FechaEntrega = request.FechaEntrega;
                        fecha = request.FechaEntrega.Value;
                    }
                    else if (atencion.IdAreaNavigation.Nombre == "Ventas")
                    {
                        throw new Exception("La fecha de entrega no puede estar vacía en ventas.");
                    }
                    if (fecha == null)
                        throw new Exception("No se pudo determinar la fecha de la atención.");
                    Cuestionario? cuestionario = await _context.Cuestionario.FirstOrDefaultAsync(c => c.IdMarca == atencion.IdMarca
                        && c.IdEstudio == atencion.IdEstudio
                        && c.IdArea == atencion.IdArea
                        && c.Estado
                        && c.FechaUsoInicio <= fecha
                        && (c.FechaUsoFin == null || c.FechaUsoFin >= fecha)
                    );
                    if (cuestionario == null)
                    {
                        throw new Exception("No hay un cuestionario activo para esta atención.");
                    }
                    else
                    {
                        atencion.IdCuestionario = cuestionario.Id;
                    }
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
            }
        }
    }
}
