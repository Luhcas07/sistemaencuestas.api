using LinqKit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Models;
using webapi.repositories.Interfaces;

namespace webapi.repositories.Repositories
{
    public class KpiRepository(IDbContextFactory<DataBaseContext> contextFactory, ILogger<KpiRepository> logger) : IKpiRepository
    {
        private readonly IDbContextFactory<DataBaseContext> _contextFactory = contextFactory;

        private readonly ILogger<KpiRepository> _logger = logger;

        public async Task<IEnumerable<KpiCsIndicadorAsesor>> ListarKpiIndicadoresCsAsesorAsync(KpiAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiCsIndicadorAsesor> query = _context.KpiCsIndicadorAsesor
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiCsIndicadorAsesor>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdConcesionario == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(kpi => kpi.IdAsesor == request.IdAsesor.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdAsesor == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiCsIndicadorConcesionario>> ListarKpiIndicadoresCsConcesionarioAsync(KpiConcesionarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiCsIndicadorConcesionario> query = _context.KpiCsIndicadorConcesionario
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiCsIndicadorConcesionario>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiCsIndicadorEntrega>> ListarKpiIndicadoresCsEntregaAsync(KpiAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiCsIndicadorEntrega> query = _context.KpiCsIndicadorEntrega
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiCsIndicadorEntrega>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdConcesionario == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(kpi => kpi.IdAsesor == request.IdAsesor.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdAsesor == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiCsAsesor>> ListarKpisCsAsesorAsync(KpiAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiCsAsesor> query = _context.KpiCsAsesor
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiCsAsesor>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdConcesionario == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(kpi => kpi.IdAsesor == request.IdAsesor.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdAsesor == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiCsConcesionario>> ListarKpisCsConcesionarioAsync(KpiConcesionarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiCsConcesionario> query = _context.KpiCsConcesionario
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiCsConcesionario>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdConcesionario == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiCsEntrega>> ListarKpisCsEntregaAsync(KpiAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiCsEntrega> query = _context.KpiCsEntrega
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiCsEntrega>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdConcesionario == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(kpi => kpi.IdAsesor == request.IdAsesor.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdAsesor == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiNpsConcesionario>> ListarKpisNpsConcesionarioAsync(KpiConcesionarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiNpsConcesionario> query = _context.KpiNpsConcesionario
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiNpsConcesionario>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdConcesionario == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteAsesor>> ListarKpisReporteAsesorAsync(KpiAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteAsesor> query = _context.KpiReporteAsesor
                .Include(kpi => kpi.IdAsesorNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiReporteAsesor>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(kpi => kpi.IdConcesionario == request.IdConcesionario.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdConcesionario == null);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(kpi => kpi.IdLocalidad == request.IdLocalidad.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdLocalidad == null);
            }
            if (request.IdAsesor.HasValue)
            {
                query = query.Where(kpi => kpi.IdAsesor == request.IdAsesor.Value);
            }
            else
            {
                query = query.Where(kpi => kpi.IdAsesor == null);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteConcesionario>> ListarKpisReporteConcesionarioAsync(KpiAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteConcesionario> query = _context.KpiReporteConcesionario
                .Include(kpi => kpi.IdRegionNavigation)
                .Include(kpi => kpi.IdConcesionarioNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
                    && kpi.IdConcesionario.HasValue
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiReporteConcesionario>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteConcesionario>> ListarKpisReporteConcesionarioRegionAsync(KpiAsesorRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteConcesionario> query = _context.KpiReporteConcesionario
                .Include(kpi => kpi.IdRegionNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
                    && !kpi.IdConcesionario.HasValue
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiReporteConcesionario>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteGeneral>> ListarKpisReporteGeneralAsync(KpiConcesionarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteGeneral> query = _context.KpiReporteGeneral
                .Include(kpi => kpi.IdConcesionarioNavigation)
                .Include(kpi => kpi.IdRegionNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
                    && kpi.IdConcesionario.HasValue
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiReporteGeneral>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteGeneral>> ListarKpisReporteGeneralRegionAsync(KpiConcesionarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteGeneral> query = _context.KpiReporteGeneral
                .Include(kpi => kpi.IdRegionNavigation)
                .Where(kpi => kpi.IdMarca == request.IdMarca
                    && kpi.IdEstudio == request.IdEstudio
                    && kpi.IdArea == request.IdArea
                    && !kpi.IdConcesionario.HasValue
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<KpiReporteGeneral>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(kpi => kpi.Anio == rango.Anio
                                               && kpi.Mes >= rango.Meses.First()
                                               && kpi.Mes <= rango.Meses.Last());
                query = query.Where(predicate);
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteIndicadorAsesor>> ListarKpisReporteIndicadorAsesorAsync(int idkpi)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteIndicadorAsesor> query = _context.KpiReporteIndicadorAsesor
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Where(kpi => kpi.IdKpiReporteAsesor == idkpi);
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteIndicadorAsesor>> ListarKpisReporteIndicadorAsesorAsync(List<int> idskpi)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteIndicadorAsesor> query = _context.KpiReporteIndicadorAsesor
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Include(kpi => kpi.IdKpiReporteAsesorNavigation)
                .Where(kpi => idskpi.Contains(kpi.IdKpiReporteAsesor));
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteIndicadorConcesionario>> ListarKpisReporteIndicadorConcesionarioAsync(int idkpi)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteIndicadorConcesionario> query = _context.KpiReporteIndicadorConcesionario
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Where(kpi => kpi.IdKpiReporteConcesionario == idkpi);
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteIndicadorConcesionario>> ListarKpisReporteIndicadorConcesionarioAsync(List<int> idskpi)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteIndicadorConcesionario> query = _context.KpiReporteIndicadorConcesionario
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Include(kpi => kpi.IdKpiReporteConcesionarioNavigation)
                .Where(kpi => idskpi.Contains(kpi.IdKpiReporteConcesionario));
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteIndicadorGeneral>> ListarKpisReporteIndicadorGeneralAsync(int idkpi)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteIndicadorGeneral> query = _context.KpiReporteIndicadorGeneral
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Where(kpi => kpi.IdKpiReporteGeneral == idkpi);
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<KpiReporteIndicadorGeneral>> ListarKpisReporteIndicadorGeneralAsync(List<int> idskpi)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<KpiReporteIndicadorGeneral> query = _context.KpiReporteIndicadorGeneral
                .Include(kpi => kpi.IdIndicadorNavigation)
                .Include(kpi => kpi.IdKpiReporteGeneralNavigation)
                .Where(kpi => idskpi.Contains(kpi.IdKpiReporteGeneral));
            return await query.ToListAsync();
        }
    }
}
