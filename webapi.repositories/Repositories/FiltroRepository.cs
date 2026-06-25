using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using webapi.entities.Dtos.Requests;
using webapi.entities.Models;
using webapi.repositories.Interfaces;

namespace webapi.repositories.Repositories
{
    public class FiltroRepository(IDbContextFactory<DataBaseContext> contextFactory, ILogger<FiltroRepository> logger) : IFiltroRepository
    {
        private readonly IDbContextFactory<DataBaseContext> _contextFactory = contextFactory;

        private readonly ILogger<FiltroRepository> _logger = logger;

        public async Task<IEnumerable<int>> ListarAnioAsync(ListAnioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Atencion> query = _context.Atencion.Where(a => a.IdMarca == request.IdMarca
                                        && a.IdEstudio == request.IdEstudio
                                        && a.IdArea == request.IdArea
                                    );
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(a => a.IdConcesionario == request.IdConcesionario.Value);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(a => a.IdLocalidad == request.IdLocalidad.Value);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(a => a.IdAsesor == request.IdAsesor.Value);
            }
            if (request.IdEstadoAtencion.HasValue)
            {
                query = query.Where(a => a.IdEstadoAtencion == request.IdEstadoAtencion.Value);
            }
            return await query.Select(a => a.IdArea == new Guid("ED154CCE-E90E-443C-B5B5-8410D3455DE0")
                                ? a.FechaEntrega!.Value.Year
                                : a.FechaApertura!.Value.Year)
                                .Distinct()
                                .ToListAsync();
        }

        public async Task<IEnumerable<int>> ListarMesAsync(ListMesRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Atencion> query = _context.Atencion
                                    .Where(a => a.IdMarca == request.IdMarca
                                        && a.IdEstudio == request.IdEstudio
                                        && a.IdArea == request.IdArea
                                        && ((a.IdArea == new Guid("ED154CCE-E90E-443C-B5B5-8410D3455DE0") && a.FechaEntrega.HasValue && a.FechaEntrega.Value.Year == request.Anio) 
                                            || (a.IdArea == new Guid("65F3809E-2404-4B17-993F-873074D82C1B") && a.FechaApertura.HasValue && a.FechaApertura.Value.Year == request.Anio)
                                        )
                                    );
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(a => a.IdConcesionario == request.IdConcesionario.Value);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(a => a.IdAsesor == request.IdAsesor.Value);
            }
            if (request.IdEstadoAtencion.HasValue)
            {
                query = query.Where(a => a.IdEstadoAtencion == request.IdEstadoAtencion.Value);
            }
            return await query.Select(a => a.IdArea == new Guid("ED154CCE-E90E-443C-B5B5-8410D3455DE0")
                                ? a.FechaEntrega!.Value.Month
                                : a.FechaApertura!.Value.Month)
                                .Distinct()
                                .ToListAsync();
        }

        public async Task<IDictionary<int, IEnumerable<int>>> ListarPeriodoAsync(ListPeriodoRequest request)
        {
            List<int> rangos = [1, 3, 12];
            IDictionary<int, IEnumerable<int>> respuesta = new Dictionary<int, IEnumerable<int>>();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Atencion> query = _context.Atencion.Where(a => a.IdMarca == request.IdMarca
                                        && a.IdEstudio == request.IdEstudio
                                        && a.IdArea == request.IdArea
                                        && a.IdEstadoAtencion == 1
                                    );
            var lista1 = query.ToList();
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(a => a.IdConcesionario == request.IdConcesionario.Value);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(a => a.IdAsesor == request.IdAsesor.Value);
            }
            if (!rangos.Contains(request.Rango))
            {
                request.Rango = 1;
            }
            if (request.Rango == 12)
            {
                IQueryable<int> queryanios = query
                    .Select(a => a.IdArea == new Guid("ED154CCE-E90E-443C-B5B5-8410D3455DE0")
                                ? a.FechaEntrega!.Value.Year
                                : a.FechaApertura!.Value.Year)
                    .Distinct()
                    .OrderBy(a => a);
                if (!queryanios.Any())
                {
                    return new Dictionary<int, IEnumerable<int>>();
                }
                int anioinicio = queryanios.First();
                int aniofin = queryanios.Last();
                for (int anioactual = anioinicio; anioactual <= aniofin; anioactual++)
                {
                    List<int> meses = Enumerable.Range(1, 12).ToList();
                    respuesta.Add(anioactual, meses);
                }
                return respuesta;
            }
            else if (request.Anio.HasValue)
            {
                var querymeses = query
                    .Where(a => (a.IdArea == new Guid("ED154CCE-E90E-443C-B5B5-8410D3455DE0") && a.FechaEntrega.HasValue && a.FechaEntrega.Value.Year == request.Anio.Value) ||
                                (a.IdArea == new Guid("65F3809E-2404-4B17-993F-873074D82C1B") && a.FechaApertura.HasValue && a.FechaApertura.Value.Year == request.Anio.Value)
                            )
                    .Select(a => a.IdArea == new Guid("ED154CCE-E90E-443C-B5B5-8410D3455DE0")
                                ? a.FechaEntrega!.Value.Month
                                : a.FechaApertura!.Value.Month)
                    .Distinct()
                    .OrderBy(m => m);
                var lista2 = querymeses.ToList();
                if (!querymeses.Any())
                {
                    return new Dictionary<int, IEnumerable<int>>();
                }
                int mesinicio = querymeses.First();
                int mesfin = querymeses.Last();
                mesinicio = ((mesinicio - 1) / request.Rango) * request.Rango + 1;
                mesfin = ((mesfin - 1) / request.Rango) * request.Rango + 1;
                for (int current = mesinicio; current <= mesfin; current += request.Rango)
                {
                    List<int> meses = Enumerable.Range(current, request.Rango).ToList();
                    respuesta.Add(current, meses);
                }
                return respuesta;
            }
            else
            {
                throw new Exception("Tiene que buscar por un año cuando busca por meses o trimestres.");
            }
        }
    }
}
