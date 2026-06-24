using LinqKit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Text;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.utils.Interfaces;

namespace webapi.repositories.Repositories
{
    public class EncuestaRepository(IDbContextFactory<DataBaseContext> contextFactory, ILogger<EncuestaRepository> logger, ISesionUtil sesionUtil, IConfiguration configuration, IGraphEnviarCorreoUtil graphSendEmail) : IEncuestaRepository
    {
        private readonly IDbContextFactory<DataBaseContext> _contextFactory = contextFactory;

        private readonly ILogger<EncuestaRepository> _logger = logger;

        private readonly ISesionUtil _sesionUtil = sesionUtil;

        private readonly IConfiguration _configuration = configuration;

        private readonly IGraphEnviarCorreoUtil _graphSendEmail = graphSendEmail;

        public async Task AgregarAsync(AddEncuestaRequest request)
        {
            HotAlert? alerta = null;
            Respuesta? respuesta_nps = null;
            Respuesta? respuesta_alerta = null;
            Respuesta? respuesta_despues_nps = null;
            List<Respuesta> respuestas = new List<Respuesta>();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    Atencion? atencion = await _context.Atencion
                        .Include(a => a.IdAreaNavigation)
                        .FirstOrDefaultAsync(a => a.Id == request.IdAtencion);
                    if (atencion == null)
                    {
                        throw new Exception("Atención realcionada no encontrada.");
                    }
                    Encuesta encuesta = new Encuesta()
                    {
                        RealizadoEn = DateTime.Now,
                        RealizadoPor = _sesionUtil.UsuarioSesion(),
                        IdAtencion = request.IdAtencion,
                        CantidadLlamada = request.CantidadLlamada
                    };
                    if (!string.IsNullOrEmpty(request.Observacion))
                    {
                        encuesta.Observacion = request.Observacion;
                    }
                    if (request.IdEstadoAtencion.HasValue)
                    {
                        atencion.IdEstadoAtencion = request.IdEstadoAtencion.Value;
                    }
                    await _context.Encuesta.AddAsync(encuesta);
                    _context.Atencion.Update(atencion);
                    await _context.SaveChangesAsync();
                    AddRespuestaRequest? respuesta_validación = request.Respuestas
                        .FirstOrDefault(r => r.IdPregunta == 1 || r.IdPregunta == 16);
                    bool respondido = respuesta_validación != null
                        && bool.TryParse(respuesta_validación.RespuestaTexto, out bool parsed)
                        && parsed;
                    bool enviar_alerta = false;
                    if (request.Respuestas.Any() && respondido)
                    {
                        foreach (AddRespuestaRequest respuestarequest in request.Respuestas)
                        {
                            List<string> tipos = ["NUMERO", "TEXTO", "BOOLEANO"];
                            Pregunta? pregunta = await _context.Pregunta
                                .Include(p => p.IdIndicadorNavigation)
                                .FirstOrDefaultAsync(p => p.Id == respuestarequest.IdPregunta);
                            if (pregunta == null)
                            {
                                throw new Exception($"No existe la pregunta: {respuestarequest.IdPregunta}");
                            }
                            Respuesta respuesta = new Respuesta()
                            {
                                IdEncuesta = encuesta.Id,
                                IdPregunta = pregunta.Id,
                                EsNps = respuestarequest.EsNps,
                                IdPreguntaNavigation = pregunta,
                                IdIndicadorNavigation = pregunta.IdIndicadorNavigation
                            };
                            if (respuestarequest.IdIndicador.HasValue && await _context.Indicador.Select(i => i.Id).ContainsAsync(respuestarequest.IdIndicador.Value))
                            {
                                if(pregunta.IdIndicador == respuestarequest.IdIndicador)
                                {
                                    respuesta.IdIndicador = respuestarequest.IdIndicador;
                                }
                                else
                                {
                                    throw new Exception($"La pregunta {pregunta.Id} no tiene relación con el indicador {respuestarequest.IdIndicador}");
                                }
                            }
                            if (tipos.Contains(respuestarequest.TipoRespuesta))
                            {
                                if (respuestarequest.TipoRespuesta == tipos[0])
                                {
                                    if (int.TryParse(respuestarequest.RespuestaTexto, out int valor_numerico))
                                    {
                                        respuesta.TipoRespuesta = respuestarequest.TipoRespuesta;
                                        respuesta.RespuestaTexto = valor_numerico.ToString();
                                    }
                                    else
                                    {
                                        throw new Exception($"La respuesta de la pregunta {respuestarequest.IdPregunta} no existe");
                                    }
                                }
                                if (respuestarequest.TipoRespuesta == tipos[1])
                                {
                                    respuesta.TipoRespuesta = respuestarequest.TipoRespuesta;
                                    respuesta.RespuestaTexto = respuestarequest.RespuestaTexto;
                                }
                                if (respuestarequest.TipoRespuesta == tipos[2])
                                {
                                    if (bool.TryParse(respuestarequest.RespuestaTexto, out bool valor_booleano))
                                    {
                                        respuesta.TipoRespuesta = respuestarequest.TipoRespuesta;
                                        respuesta.RespuestaTexto = valor_booleano.ToString();
                                    }
                                    else
                                    {
                                        throw new Exception($"La respuesta de la pregunta {respuestarequest.IdPregunta} no existe");
                                    }
                                }
                            }
                            else
                            {
                                throw new Exception($"El tipo de pregunta {respuestarequest.TipoRespuesta} no existe");
                            }
                            if (!string.IsNullOrEmpty(respuestarequest.TipoCliente))
                            {
                                respuesta.TipoCliente = respuestarequest.TipoCliente;
                            }
                            respuestas.Add(respuesta);
                        }
                        await _context.Respuesta.AddRangeAsync(respuestas);
                        await _context.SaveChangesAsync();
                        if (respuestas.Any(r => r.Id == 0))
                        {
                            throw new Exception("Error al guardar las respuestas: uno o más Ids no fueron generados.");
                        }
                        respuesta_nps = respuestas.FirstOrDefault(r => r.EsNps);
                        if (respuesta_nps == null)
                        {
                            throw new Exception("La pregunta NPS no fue respondida.");
                        }
                        var areasConAlerta = new HashSet<string> { "Servicios", "Ventas" };
                        if (areasConAlerta.Contains(atencion.IdAreaNavigation.Nombre))
                        {
                            respuesta_alerta = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation != null &&
                                                                    (r.IdPregunta == 15 || r.IdPregunta == 31)
                            );
                            if (respuesta_alerta == null)
                            {
                                _logger.LogWarning("No se encontró la pregunta de alerta para el área {Area}.", atencion.IdAreaNavigation.Nombre);
                            }
                        }
                        enviar_alerta = respuesta_alerta?.RespuestaTexto == "True";
                        respuesta_despues_nps = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation != null
                            && (atencion.IdAreaNavigation.Nombre == "Servicios" || atencion.IdAreaNavigation.Nombre == "Ventas") 
                            && (r.IdPreguntaNavigation.Numero == "1.1" || r.IdPreguntaNavigation.Numero == "1.2" || r.IdPreguntaNavigation.Numero == "1.3")
                        );
                        if(respuesta_despues_nps == null)
                        {
                            throw new Exception("La pregunta después del NPS no fue respondida.");
                        }
                        if (respuesta_nps.TipoCliente != "P")
                        {
                            if (int.TryParse(respuesta_nps.RespuestaTexto, out int notaNps))
                            {
                                alerta = new HotAlert()
                                {
                                    IdRespuesta = respuesta_nps.Id,
                                    Mensaje = respuesta_despues_nps.RespuestaTexto ?? "",
                                    Nota = notaNps
                                };
                                await _context.HotAlert.AddAsync(alerta);
                                await _context.SaveChangesAsync();
                            }
                        }
                        var indicadoresAsesor = new HashSet<int> { 1, 2, 3, 8 };
                        var indicadoresEntrega = new HashSet<int> { 4, 5, 6 };
                        var indicadoresGeneral = new HashSet<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
                        var respuestas_cs_asesor = respuestas.
                            Where(r => int.TryParse(r.RespuestaTexto, out _) && !r.EsNps && r.IdIndicador.HasValue && indicadoresAsesor.Contains(r.IdIndicador.Value)).ToList();
                        var respuestas_cs_entrega = respuestas.
                            Where(r => int.TryParse(r.RespuestaTexto, out _) && !r.EsNps && r.IdIndicador.HasValue && indicadoresEntrega.Contains(r.IdIndicador.Value)).ToList();
                        var respuestas_cs_general = respuestas.
                            Where(r => int.TryParse(r.RespuestaTexto, out _) && !r.EsNps && r.IdIndicador.HasValue && indicadoresGeneral.Contains(r.IdIndicador.Value)).ToList();
                        encuesta.CsAsesor = respuestas_cs_asesor.Count > 0 ? (decimal)respuestas_cs_asesor.Count(r => r.TipoCliente == "P") / respuestas_cs_asesor.Count : 0;
                        encuesta.CsEntregar = respuestas_cs_entrega.Count > 0 ? (decimal)respuestas_cs_entrega.Count(r => r.TipoCliente == "P") / respuestas_cs_entrega.Count : 0;
                        encuesta.CsGeneral = respuestas_cs_general.Count > 0 ? (decimal)respuestas_cs_general.Count(r => r.TipoCliente == "P") / respuestas_cs_general.Count : 0;
                        encuesta.IdHotAlert = alerta?.Id;
                        _context.Encuesta.Update(encuesta);
                        await _context.SaveChangesAsync();
                    }
                    await _context.Database.ExecuteSqlRawAsync("EXEC sp_RecalcularKpi @p0", encuesta.IdAtencion);
                    //await _context.Database.ExecuteSqlRawAsync("EXEC sp_RecalcularKpi @p0", encuesta.Id);
                    await transaction.CommitAsync();
                    if (alerta != null && enviar_alerta)
                    {
                        await EnviarAlertaCorreoAsync(alerta, atencion, respuestas);
                    }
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
                    alerta = null;
                    respuesta_nps = null;
                    respuesta_alerta = null;
                    respuesta_despues_nps = null;
                    respuestas = new List<Respuesta>();
                }
            }
        }

        public async Task<IEnumerable<Encuesta>> ListarAsync(ListEncuestaRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Encuesta> query = _context.Encuesta
                .Include(e => e.Respuesta)
                .Include(e => e.IdAtencionNavigation)
                .Include(e => e.IdAtencionNavigation.IdMarcaNavigation)
                .Include(e => e.IdAtencionNavigation.IdEstudioNavigation)
                .Include(e => e.IdAtencionNavigation.IdAreaNavigation)
                .Include(e => e.IdAtencionNavigation.IdAsesorNavigation)
                .Include(e => e.IdAtencionNavigation.IdLocalidadNavigation)
                .Include(e => e.IdAtencionNavigation.IdConcesionarioNavigation)
                .Include(e => e.IdAtencionNavigation.IdEstadoAtencionNavigation)
                .Where(e => e.IdAtencionNavigation.IdMarca == request.IdMarca
                && e.IdAtencionNavigation.IdEstudio == request.IdEstudio
                && e.IdAtencionNavigation.IdArea == request.IdArea
                && ((e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas"
                                               && e.IdAtencionNavigation.FechaEntrega != null
                                               && e.IdAtencionNavigation.FechaEntrega.Value.Year == request.Anio)
                || (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios"
                                               && e.IdAtencionNavigation.FechaApertura != null
                                               && e.IdAtencionNavigation.FechaApertura.Value.Year == request.Anio))
            );
            if (request.Mes.HasValue)
            {
                query = query.Where(e => (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas"
                                               && e.IdAtencionNavigation.FechaEntrega != null
                                               && e.IdAtencionNavigation.FechaEntrega.Value.Month == request.Mes.Value)
                || (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios"
                                               && e.IdAtencionNavigation.FechaApertura != null
                                               && e.IdAtencionNavigation.FechaApertura.Value.Month == request.Mes.Value));
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(e => e.IdAtencionNavigation.IdConcesionario == request.IdConcesionario.Value);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(e => e.IdAtencionNavigation.IdLocalidad == request.IdLocalidad.Value);
            }
            if (request.IdEstadoAtencion.HasValue)
            {
                query = query.Where(e => e.IdAtencionNavigation.IdEstadoAtencion == request.IdEstadoAtencion.Value);
            }
            if (request.TieneHotAlert)
            {
                query = query.Where(e => e.IdHotAlert != null);
            }
            if (!string.IsNullOrEmpty(request.Buscar))
            {
                query = query.Where(e =>
                    (!string.IsNullOrEmpty(e.IdAtencionNavigation.Cliente) && e.IdAtencionNavigation.Cliente.ToLower().Contains(request.Buscar)) ||
                    (!string.IsNullOrEmpty(e.IdAtencionNavigation.Contacto) && e.IdAtencionNavigation.Contacto.ToLower().Contains(request.Buscar)) ||
                    (!string.IsNullOrEmpty(e.IdAtencionNavigation.Placa) && e.IdAtencionNavigation.Placa.ToLower().Contains(request.Buscar)) ||
                    (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios" && !string.IsNullOrEmpty(e.IdAtencionNavigation.NumeroOt) && e.IdAtencionNavigation.NumeroOt.ToLower().Contains(request.Buscar)) ||
                    (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas" && !string.IsNullOrEmpty(e.IdAtencionNavigation.Serie) && e.IdAtencionNavigation.Serie.ToLower().Contains(request.Buscar))
                );
            }
            return await query.ToListAsync();
        }

        public async Task<IEnumerable<Encuesta>> ListarAsync(DescargaBaseRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Encuesta> query = _context.Encuesta
                .Include(a => a.IdAtencionNavigation)
                .Include(a => a.IdAtencionNavigation.IdAreaNavigation)
                .Include(a => a.IdAtencionNavigation.IdAsesorNavigation)
                .Include(a => a.IdAtencionNavigation.IdConcesionarioNavigation)
                .Include(a => a.IdAtencionNavigation.IdLocalidadNavigation)
                .Include(a => a.IdAtencionNavigation.IdEstadoAtencionNavigation)
                .Where(a => a.IdAtencionNavigation.IdMarca == request.IdMarca
                && a.IdAtencionNavigation.IdEstudio == request.IdEstudio
                && a.IdAtencionNavigation.IdArea == request.IdArea
            );
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(e => e.IdAtencionNavigation.IdConcesionario == request.IdConcesionario.Value);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(e => e.IdAtencionNavigation.IdLocalidad == request.IdLocalidad.Value);
            }
            if (request.Mes.HasValue)
            {
                query = query.Where(e => (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios" && e.IdAtencionNavigation.FechaApertura.HasValue && e.IdAtencionNavigation.FechaApertura.Value.Month == request.Mes.Value) ||
                (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas" && e.IdAtencionNavigation.FechaEntrega.HasValue && e.IdAtencionNavigation.FechaEntrega.Value.Month == request.Mes.Value));
            }
            return await query.ToListAsync();
        }

        public async Task ModificarAsync(UpdateEncuestaRequest request)
        {
            HotAlert? alerta = null;
            Respuesta? respuesta_nps = null;
            Respuesta? respuesta_alerta = null;
            Respuesta? respuesta_despues_nps = null;
            List<Respuesta> respuestas = new List<Respuesta>();
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    Encuesta? encuesta = await _context.Encuesta.FirstOrDefaultAsync(e => e.Id == request.Id);
                    if(encuesta == null)
                    {
                        throw new Exception("Encuesta no encontrada");
                    }
                    Atencion? atencion = await _context.Atencion
                        .Include(a => a.IdAreaNavigation)
                        .FirstOrDefaultAsync(a => a.Id == encuesta.IdAtencion);
                    if (atencion == null)
                    {
                        throw new Exception("Atención realcionada no encontrada.");
                    }
                    if (!string.IsNullOrEmpty(request.Observacion))
                    {
                        encuesta.Observacion = request.Observacion;
                    }
                    if (request.IdEstadoAtencion.HasValue)
                    {
                        atencion.IdEstadoAtencion = request.IdEstadoAtencion.Value;
                    }
                    encuesta.RealizadoPor = _sesionUtil.UsuarioSesion();
                    encuesta.CantidadLlamada = request.CantidadLlamada;
                    _context.Encuesta.Update(encuesta);
                    var respuestasAnteriores = await _context.Respuesta
                        .Include(r => r.HotAlert)
                        .Where(r => r.IdEncuesta == encuesta.Id)
                        .ToListAsync();
                    if (encuesta.IdHotAlert.HasValue)
                    {
                        var hotAlertAnterior = await _context.HotAlert
                            .FirstOrDefaultAsync(h => h.Id == encuesta.IdHotAlert.Value);
                        if (hotAlertAnterior != null)
                        {
                            _context.HotAlert.Remove(hotAlertAnterior);
                        }
                        encuesta.IdHotAlert = null;
                    }
                    _context.Respuesta.RemoveRange(respuestasAnteriores);
                    await _context.SaveChangesAsync();
                    AddRespuestaRequest? respuesta_validación = request.Respuestas
                        .FirstOrDefault(r => r.IdPregunta == 1 || r.IdPregunta == 16);
                    bool respondido = respuesta_validación != null
                        && bool.TryParse(respuesta_validación.RespuestaTexto, out bool parsed)
                        && parsed;
                    bool enviar_alerta = false;
                    if (request.Respuestas.Any() && respondido)
                    {
                        foreach (AddRespuestaRequest respuestarequest in request.Respuestas)
                        {
                            List<string> tipos = ["NUMERO", "TEXTO", "BOOLEANO"];
                            Pregunta? pregunta = await _context.Pregunta
                                .Include(p => p.IdIndicadorNavigation)
                                .FirstOrDefaultAsync(p => p.Id == respuestarequest.IdPregunta);
                            if (pregunta == null)
                            {
                                throw new Exception($"No existe la pregunta: {respuestarequest.IdPregunta}");
                            }
                            Respuesta respuesta = new Respuesta()
                            {
                                IdEncuesta = encuesta.Id,
                                IdPregunta = pregunta.Id,
                                EsNps = respuestarequest.EsNps,
                                IdPreguntaNavigation = pregunta,
                                IdIndicadorNavigation = pregunta.IdIndicadorNavigation
                            };
                            if (respuestarequest.IdIndicador.HasValue && await _context.Indicador.Select(i => i.Id).ContainsAsync(respuestarequest.IdIndicador.Value))
                            {
                                if (pregunta.IdIndicador == respuestarequest.IdIndicador)
                                {
                                    respuesta.IdIndicador = respuestarequest.IdIndicador;
                                }
                                else
                                {
                                    throw new Exception($"La pregunta {pregunta.Id} no tiene relación con el indicador {respuestarequest.IdIndicador}");
                                }
                            }
                            if (tipos.Contains(respuestarequest.TipoRespuesta))
                            {
                                if (respuestarequest.TipoRespuesta == tipos[0])
                                {
                                    if (int.TryParse(respuestarequest.RespuestaTexto, out int valor_numerico))
                                    {
                                        respuesta.TipoRespuesta = respuestarequest.TipoRespuesta;
                                        respuesta.RespuestaTexto = valor_numerico.ToString();
                                    }
                                    else
                                    {
                                        throw new Exception($"La respuesta de la pregunta {respuestarequest.IdPregunta} no existe");
                                    }
                                }
                                if (respuestarequest.TipoRespuesta == tipos[1])
                                {
                                    respuesta.TipoRespuesta = respuestarequest.TipoRespuesta;
                                    respuesta.RespuestaTexto = respuestarequest.RespuestaTexto;
                                }
                                if (respuestarequest.TipoRespuesta == tipos[2])
                                {
                                    if (bool.TryParse(respuestarequest.RespuestaTexto, out bool valor_booleano))
                                    {
                                        respuesta.TipoRespuesta = respuestarequest.TipoRespuesta;
                                        respuesta.RespuestaTexto = valor_booleano.ToString();
                                    }
                                    else
                                    {
                                        throw new Exception($"La respuesta de la pregunta {respuestarequest.IdPregunta} no existe");
                                    }
                                }
                            }
                            else
                            {
                                throw new Exception($"El tipo de pregunta {respuestarequest.TipoRespuesta} no existe");
                            }
                            if (!string.IsNullOrEmpty(respuestarequest.TipoCliente))
                            {
                                respuesta.TipoCliente = respuestarequest.TipoCliente;
                            }
                            respuestas.Add(respuesta);
                        }
                        await _context.Respuesta.AddRangeAsync(respuestas);
                        await _context.SaveChangesAsync();
                        if (respuestas.Any(r => r.Id == 0))
                        {
                            throw new Exception("Error al guardar las respuestas: uno o más Ids no fueron generados.");
                        }
                        respuesta_nps = respuestas.FirstOrDefault(r => r.EsNps);
                        if (respuesta_nps == null)
                        {
                            throw new Exception("La pregunta NPS no fue respondida.");
                        }
                        var areasConAlerta = new HashSet<string> { "Servicios", "Ventas" };
                        if (areasConAlerta.Contains(atencion.IdAreaNavigation.Nombre))
                        {
                            respuesta_alerta = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation != null &&
                                                                    (r.IdPregunta == 15 || r.IdPregunta == 31)
                            );
                            if (respuesta_alerta == null)
                            {
                                _logger.LogWarning("No se encontró la pregunta de alerta para el área {Area}.", atencion.IdAreaNavigation.Nombre);
                            }
                        }
                        enviar_alerta = respuesta_alerta?.RespuestaTexto == "True";
                        respuesta_despues_nps = respuestas.FirstOrDefault(r => (atencion.IdAreaNavigation.Nombre == "Servicios" || atencion.IdAreaNavigation.Nombre == "Ventas")
                            && (r.IdPreguntaNavigation.Numero == "1.1" || r.IdPreguntaNavigation.Numero == "1.2" || r.IdPreguntaNavigation.Numero == "1.3")
                        );
                        if (respuesta_despues_nps == null)
                        {
                            throw new Exception("La pregunta después del NPS no fue respondida.");
                        }
                        if (respuesta_nps.TipoCliente != "P")
                        {
                            if (int.TryParse(respuesta_nps.RespuestaTexto, out int notaNps))
                            {
                                alerta = new HotAlert()
                                {
                                    IdRespuesta = respuesta_nps.Id,
                                    Mensaje = respuesta_despues_nps.RespuestaTexto ?? "",
                                    Nota = notaNps
                                };
                                await _context.HotAlert.AddAsync(alerta);
                                await _context.SaveChangesAsync();
                            }
                        }
                        var indicadoresAsesor = new HashSet<int> { 1, 2, 3, 8 };
                        var indicadoresEntrega = new HashSet<int> { 4, 5, 6 };
                        var indicadoresGeneral = new HashSet<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
                        var respuestas_cs_asesor = respuestas.
                            Where(r => int.TryParse(r.RespuestaTexto, out _) && !r.EsNps && r.IdIndicador.HasValue && indicadoresAsesor.Contains(r.IdIndicador.Value)).ToList();
                        var respuestas_cs_entrega = respuestas.
                            Where(r => int.TryParse(r.RespuestaTexto, out _) && !r.EsNps && r.IdIndicador.HasValue && indicadoresEntrega.Contains(r.IdIndicador.Value)).ToList();
                        var respuestas_cs_general = respuestas.
                            Where(r => int.TryParse(r.RespuestaTexto, out _) && !r.EsNps && r.IdIndicador.HasValue && indicadoresGeneral.Contains(r.IdIndicador.Value)).ToList();
                        encuesta.CsAsesor = respuestas_cs_asesor.Count > 0 ? (decimal)respuestas_cs_asesor.Count(r => r.TipoCliente == "P") / (decimal)respuestas_cs_asesor.Count : 0m;
                        encuesta.CsEntregar = respuestas_cs_entrega.Count > 0 ? (decimal)respuestas_cs_entrega.Count(r => r.TipoCliente == "P") / (decimal)respuestas_cs_entrega.Count : 0m;
                        encuesta.CsGeneral = respuestas_cs_general.Count > 0 ? (decimal)respuestas_cs_general.Count(r => r.TipoCliente == "P") / (decimal)respuestas_cs_general.Count : 0m;
                        encuesta.IdHotAlert = alerta?.Id;
                        _context.Encuesta.Update(encuesta);
                        await _context.SaveChangesAsync();
                    }
                    await _context.Database.ExecuteSqlRawAsync("EXEC sp_RecalcularKpi @p0", encuesta.IdAtencion);
                    //await _context.Database.ExecuteSqlRawAsync("EXEC sp_RecalcularKpi @p0", encuesta.Id);
                    await transaction.CommitAsync();
                    if (alerta != null && enviar_alerta)
                    {
                        await EnviarAlertaCorreoAsync(alerta, atencion, respuestas);
                    }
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
                    alerta = null;
                    respuesta_nps = null;
                    respuesta_alerta = null;
                    respuesta_despues_nps = null;
                    respuestas = new List<Respuesta>();
                }
            }
        }

        public async Task<IEnumerable<Respuesta>> ListarRespuestasAsync(int idencuesta)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Respuesta
                .Include(r => r.IdIndicadorNavigation)
                .Include(r => r.IdPreguntaNavigation)
                .Where(r => r.IdEncuesta == idencuesta).ToListAsync();
        }

        public async Task<IEnumerable<Encuesta>> ListarAsync(KpiConcesionarioRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Encuesta> query = _context.Encuesta
                .Include(a => a.IdAtencionNavigation)
                .Include(a => a.IdAtencionNavigation.IdAreaNavigation)
                .Include(a => a.IdAtencionNavigation.IdAsesorNavigation)
                .Include(a => a.IdAtencionNavigation.IdConcesionarioNavigation)
                .Include(a => a.IdAtencionNavigation.IdEstadoAtencionNavigation)
                .Where(a => a.IdAtencionNavigation.IdMarca == request.IdMarca
                && a.IdAtencionNavigation.IdEstudio == request.IdEstudio
                && a.IdAtencionNavigation.IdArea == request.IdArea
            );
            if (request.Periodos?.Count > 0)
            {
                var predicate = PredicateBuilder.New<Encuesta>(false);
                foreach (var rango in request.Periodos)
                    predicate = predicate.Or(e =>
                                               (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas"
                                               && e.IdAtencionNavigation.FechaEntrega != null
                                               && e.IdAtencionNavigation.FechaEntrega >= rango.FechaInicio
                                               && e.IdAtencionNavigation.FechaEntrega <= rango.FechaFin) ||
                                               (e.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios"
                                               && e.IdAtencionNavigation.FechaApertura != null
                                               && e.IdAtencionNavigation.FechaApertura >= rango.FechaInicio
                                               && e.IdAtencionNavigation.FechaApertura <= rango.FechaFin)
                                               && e.IdAtencionNavigation.IdEstadoAtencion == 1);
                query = query.Where(predicate);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(e => e.IdAtencionNavigation.IdConcesionario == request.IdLocalidad.Value);
            }
            return await query.ToListAsync();
        }

        public async Task<HotAlert?> BuscarHotAlertAsync(int idencuesta)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            Encuesta? encuesta = await _context.Encuesta.FirstOrDefaultAsync(e => e.Id == idencuesta);
            if (encuesta == null)
            {
                throw new Exception("Encuesta no encontrada");
            }
            IEnumerable<Respuesta> respuestas = await ListarRespuestasAsync(idencuesta);
            Respuesta? respuesta_nps = respuestas.FirstOrDefault(r => r.EsNps);
            if (respuesta_nps == null || respuesta_nps.TipoCliente == "P")
            {
                return null;
            }
            return await _context.HotAlert.FirstOrDefaultAsync(a => a.IdRespuesta == respuesta_nps.Id);
        }

        public async Task<IEnumerable<Respuesta>> ListarRespuestasNpsAsync(ListEncuestaRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            IQueryable<Respuesta> query = _context.Respuesta
                .Include(r => r.IdEncuestaNavigation.IdAtencionNavigation)
                .Include(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation)
                .Include(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdAsesorNavigation)
                .Include(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdConcesionarioNavigation)
                .Include(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdEstadoAtencionNavigation)
                .Where(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdMarca == request.IdMarca
                && r.IdEncuestaNavigation.IdAtencionNavigation.IdEstudio == request.IdEstudio
                && r.IdEncuestaNavigation.IdAtencionNavigation.IdArea == request.IdArea
                && r.EsNps
                && ((r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas"
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega != null
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega.Value.Year == request.Anio)
                || (r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios"
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura != null
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura.Value.Year == request.Anio))
            );
            if (request.Mes.HasValue)
            {
                query = query.Where(r => (r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas"
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega != null
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega.Value.Month == request.Mes.Value)
                || (r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios"
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura != null
                                               && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura.Value.Month == request.Mes.Value));
            }
            if (request.IdConcesionario.HasValue)
            {
                query = query.Where(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdConcesionario == request.IdConcesionario.Value);
            }
            if (request.IdLocalidad.HasValue)
            {
                query = query.Where(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdLocalidad == request.IdLocalidad.Value);
            }
            if (request.IdEstadoAtencion.HasValue)
            {
                query = query.Where(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdEstadoAtencion == request.IdEstadoAtencion.Value);
            }
            if (request.TieneHotAlert)
            {
                query = query.Where(r => r.IdEncuestaNavigation.IdHotAlert != null);
            }
            if (!string.IsNullOrEmpty(request.Buscar))
            {
                query = query.Where(r =>
                    (!string.IsNullOrEmpty(r.IdEncuestaNavigation.IdAtencionNavigation.Cliente) && r.IdEncuestaNavigation.IdAtencionNavigation.Cliente.ToLower().Contains(request.Buscar)) ||
                    (!string.IsNullOrEmpty(r.IdEncuestaNavigation.IdAtencionNavigation.Contacto) && r.IdEncuestaNavigation.IdAtencionNavigation.Contacto.ToLower().Contains(request.Buscar)) ||
                    (!string.IsNullOrEmpty(r.IdEncuestaNavigation.IdAtencionNavigation.Placa) && r.IdEncuestaNavigation.IdAtencionNavigation.Placa.ToLower().Contains(request.Buscar)) ||
                    (r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios" && !string.IsNullOrEmpty(r.IdEncuestaNavigation.IdAtencionNavigation.NumeroOt) && r.IdEncuestaNavigation.IdAtencionNavigation.NumeroOt.ToLower().Contains(request.Buscar)) ||
                    (r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas" && !string.IsNullOrEmpty(r.IdEncuestaNavigation.IdAtencionNavigation.Serie) && r.IdEncuestaNavigation.IdAtencionNavigation.Serie.ToLower().Contains(request.Buscar))
                );
            }
            return await query.ToListAsync();
        }

        public async Task JustificarAsync(JustificacionRequest request)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    HotAlert? alerta = await _context.HotAlert.FirstOrDefaultAsync(a => a.Id == request.IdHotAlert);
                    if (alerta == null)
                    {
                        throw new Exception("Hot Alert no encontrado.");
                    }
                    alerta.Justificacion = request.Texto;
                    _context.HotAlert.Update(alerta);
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError("Error: {Error}", ex.Message);
                    throw new Exception(ex.Message);
                }
            }
        }

        public async Task<Encuesta?> BuscarAsync(int id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            return await _context.Encuesta
                .Include(e => e.IdAtencionNavigation)
                .Include(e => e.IdAtencionNavigation.IdConcesionarioNavigation)
                .Include(e => e.IdAtencionNavigation.IdAsesorNavigation)
                .Include(e => e.IdAtencionNavigation.IdMarcaNavigation)
                .Include(e => e.IdAtencionNavigation.IdAreaNavigation)
                .Include(e => e.IdAtencionNavigation.IdEstudioNavigation)
                .Include(e => e.IdAtencionNavigation.IdEstadoAtencionNavigation)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task EliminarAsync(int id)
        {
            _logger.LogInformation("EliminarAsync Id: {Id}", id);
            await using var _context = await _contextFactory.CreateDbContextAsync();
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    Encuesta? encuesta = await _context.Encuesta.FirstOrDefaultAsync(e => e.Id == id);
                    if(encuesta != null)
                    {
                        Atencion? atencion = await _context.Atencion.FirstOrDefaultAsync(a => a.Id == encuesta.IdAtencion);
                        IEnumerable<Respuesta> respuestas = await _context.Respuesta.Where(r => r.IdEncuesta == id).ToListAsync();
                        _context.Respuesta.RemoveRange(respuestas);
                        _context.Encuesta.Remove(encuesta);
                        await _context.SaveChangesAsync();
                        if (atencion != null)
                        {
                            atencion.IdEstadoAtencion = null;
                            _context.Atencion.Update(atencion);
                            await _context.SaveChangesAsync();
                            await _context.Database.ExecuteSqlRawAsync("EXEC sp_RecalcularKpi @p0", atencion.Id);
                        }
                        await transaction.CommitAsync();
                    }
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error en EliminarAsync Id: {Id}", id);
                    throw new Exception(ex.Message);
                }
            }
        }

        #region Métodos Privados

        private async Task EnviarAlertaCorreoAsync(
            HotAlert alerta,
            Atencion atencion,
            List<Respuesta> respuestas
            )
        {
            try
            {
                await using var _context = await _contextFactory.CreateDbContextAsync();
                _logger.LogInformation("Enviando correo de HotAlert para Survey del cliente");
                var asesor = await _context.Asesor
                    .FirstOrDefaultAsync(a => a.Id == atencion.IdAsesor);
                var concesionario = await _context.Concesionario
                    .FirstOrDefaultAsync(d => d.Id == atencion.IdConcesionario);
                if (asesor == null || concesionario == null)
                {
                    _logger.LogWarning("No se encontraron datos completos para el correo");
                    return;
                }
                string asunto = $"🚨 HOT ALERT - {concesionario.Nombre} {concesionario.Localidad} - Atención #{atencion.Id} - NPS: {alerta.Nota}/10";
                string cuerpo = await ConstruirCuerpoCorreoAsync(
                    alerta,
                    atencion,
                    asesor,
                    concesionario,
                    respuestas);
                //await _graphSendEmail.EnviarCorreoAsync("jjvc2810@gmail.com", subject, body);
                if (string.IsNullOrEmpty(asesor.Correo))
                {
                    throw new Exception("El asesor no tiene correo.");
                }
                await _graphSendEmail.EnviarCorreoAsync(asesor.Correo, asunto, cuerpo);
                _logger.LogInformation("Correo de HotAlert enviado exitosamente");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al enviar correo de HotAlert");
                throw new Exception(ex.Message);
            }
        }

        private async Task<string> ConstruirCuerpoCorreoAsync(
            HotAlert alerta,
            Atencion atencion,
            Asesor asesor,
            Concesionario concesionario,
            List<Respuesta> respuestas)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            HotAlert? alertacargada = await _context.HotAlert
                .Include(h => h.IdRespuestaNavigation)
                    .ThenInclude(r => r.IdPreguntaNavigation)
                .FirstOrDefaultAsync(h => h.Id == alerta.Id);
            if (alertacargada == null)
            {
                throw new Exception("Alerta no encontrada");
            }
            try
            {
                _logger.LogInformation("Construyendo cuerpo del correo...");
                _logger.LogInformation("Total de respuestas: {Count}", respuestas?.Count ?? 0);
                string answersTable = ConstruirTablaRespuestas(respuestas);
                string phone1 = atencion.Telefono1 ?? "s/d";
                string phone2 = atencion.Telefono2 ?? "s/d";
                Area? area = await _context.Area.FirstOrDefaultAsync(a => a.Id == atencion.IdArea);
                if (area == null)
                {
                    throw new Exception("El area no existe.");
                }
                bool esVentas = area.Nombre == "Ventas";
                string nombre_area = area.Nombre == "Servicios" ? "del Servicio" : "de la Venta";
                string mensaje = !string.IsNullOrEmpty(alertacargada.Mensaje)
                    ? alertacargada.Mensaje
                    : "Sin comentario";
                string html = $@"
                <!DOCTYPE html>
                <html lang='es'>
                <head>
                    <meta charset='UTF-8'>
                    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                    <title>Hot Alert - Atención #{atencion.Id}</title>
                    <style>
                        body {{
                            font-family: Arial, sans-serif;
                            line-height: 1.6;
                            color: #333;
                            max-width: 800px;
                            margin: 0 auto;
                            padding: 20px;
                        }}
                        .header {{
                            text-align: center;
                            background-color: #d32f2f;
                            color: white;
                            padding: 20px;
                            border-radius: 5px;
                            margin-bottom: 20px;
                        }}
                        .header h1 {{
                            margin: 0;
                            font-size: 24px;
                        }}
                        .section {{
                            margin-bottom: 20px;
                            padding: 15px;
                            background-color: #f5f5f5;
                            border-radius: 5px;
                        }}
                        .section-title {{
                            color: #d32f2f;
                            border-bottom: 2px solid #d32f2f;
                            padding-bottom: 5px;
                            margin-bottom: 15px;
                            font-weight: bold;
                        }}
                        .info-grid {{
                            display: grid;
                            grid-template-columns: repeat(2, 1fr);
                            gap: 10px;
                        }}
                        .info-item {{
                            margin-bottom: 10px;
                        }}
                        .info-label {{
                            font-weight: bold;
                            color: #555;
                        }}
                        .info-value {{
                            color: #333;
                        }}
                        .alert-details {{
                            background-color: #ffebee;
                            border-left: 4px solid #d32f2f;
                            padding: 15px;
                            margin: 20px 0;
                        }}
                        .answers-table {{
                            width: 100%;
                            border-collapse: collapse;
                            margin-top: 10px;
                        }}
                        .answers-table th {{
                            background-color: #2c3e50;
                            color: white;
                            padding: 10px;
                            text-align: left;
                        }}
                        .answers-table td {{
                            padding: 10px;
                            border-bottom: 1px solid #ddd;
                        }}
                        .answers-table tr:nth-child(even) {{
                            background-color: #f9f9f9;
                        }}
                        .answers-table tr:hover {{
                            background-color: #f5f5f5;
                        }}
                        .nps-score {{
                            font-size: 24px;
                            font-weight: bold;
                            color: #d32f2f;
                            text-align: center;
                            margin: 20px 0;
                        }}
                        .footer {{
                            text-align: center;
                            margin-top: 30px;
                            padding-top: 20px;
                            border-top: 1px solid #ddd;
                            color: #777;
                            font-size: 12px;
                        }}
                    </style>
                </head>
                <body>
                    <div class='header'>
                        <h1>🚨 Plataforma de Satisfacción</h1>
                        <p>Se ha detectado una oportunidad de mejora crítica</p>
                    </div>

                    <div class='nps-score'>
                        ⚠️ NPS CRÍTICO: {alertacargada.Nota}/10 ⚠️
                    </div>

                    <div class='section'>
                        <div class='section-title'>Información {nombre_area}</div>
                        <div class='info-grid'>
                            <div class='info-item'>
                                <span class='info-value'>Le informamos que, durante la ejecución de encuestas del proyecto CS Hino, se han registrado oportunidades de mejora para los procesos que conciernen a la atención de uno de sus clientes. Con el objetivo de mejorar la experiencia de este, adjuntamos la información de la encuesta y esperamos sea de beneficio para su gestión.</span><br>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>Concesionario:</span><br>
                                <span class='info-value'>{concesionario.Nombre} {concesionario.Localidad}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>Razón Social:</span><br>
                                <span class='info-value'>{atencion.Cliente ?? "No especificado"}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>Contacto:</span><br>
                                <span class='info-value'>{atencion.Contacto ?? "No especificado"}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>Teléfonos:</span><br>
                                <span class='info-value'>{phone1 ?? "s/d"} | {phone2 ?? "s/d"}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'># Placa:</span><br>
                                <span class='info-value'>{atencion.Placa ?? "No especificado"}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>Asesor:</span><br>
                                <span class='info-value'>{asesor.NombreCompleto}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>{(area.Nombre == "Ventas" ? "Fecha Entrega" : "Fecha Apertura")}:</span><br>
                                <span class='info-value'>{(area.Nombre == "Ventas" ? atencion.FechaEntrega : atencion.FechaApertura):dd/MM/yyyy}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>Fecha Encuesta:</span><br>
                                <span class='info-value'>{DateTime.Now:dd/MM/yyyy HH:mm:ss}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>{(area.Nombre == "Ventas" ? "#Serie" : "# OT")}:</span><br>
                                <span class='info-value'>{(area.Nombre == "Ventas" ? atencion.Serie ?? "No especificado" : atencion.NumeroOt ?? "No especificado")}</span>
                            </div>
                            <div class='info-item'>
                                <span class='info-label'>Kilometraje:</span><br>
                                <span class='info-value'>{atencion.Odometro?.ToString("N0") ?? "No especificado"}</span>
                            </div>
                        </div>
                    </div>

                    <div class='alert-details'>
                        <div class='section-title'>Detalles del Hot Alert</div>
                        <div class='info-item'>
                            <span class='info-label'>Pregunta N°:</span>
                            <span class='info-value'>{alertacargada.IdRespuestaNavigation.IdPreguntaNavigation.Numero}</span>
                        </div>
                        <div class='info-item'>
                            <span class='info-label'>Calificación NPS:</span>
                            <span class='info-value'>{alertacargada.Nota}/10</span>
                        </div>
                        <div class='info-item'>
                            <span class='info-label'>Voz del Cliente:</span><br>
                            <span class='info-value'><em>""{mensaje}""</em></span>
                        </div>
                    </div>

                    <div class='section'>
                        <div class='section-title'>Resumen de la Encuesta</div>
                        <table class='answers-table'>
                            <thead>
                                <tr>
                                    <th>Item Calificatorio</th>
                                    <th>Respuesta</th>
                                </tr>
                            </thead>
                            <tbody>
                                {ConstruirRespuestaFila(respuestas, esVentas, concesionario)}
                            </tbody>
                        </table>
                    </div>

                    <div class='section'>
                        <div class='section-title'>Información Adicional</div>
                        <p>
                            <strong>Mensaje:</strong> Le informamos que, durante la ejecución de encuestas del proyecto CS Hino, 
                            se han registrado oportunidades de mejora para los procesos que conciernen a la atención de uno de sus clientes. 
                            Con el objetivo de mejorar la experiencia de este, adjuntamos la información de la encuesta y esperamos 
                            sea de beneficio para su gestión.
                        </p>
                    </div>

                    <div class='footer'>
                        <p>© {DateTime.Now.Year} - Sistema de Satisfacción</p>
                        <p>Este es un correo automático generado por el sistema. Por favor no responder.</p>
                    </div>
                </body>
                </html>";
                _logger.LogInformation("Cuerpo del correo construido exitosamente ({Length} caracteres)", html.Length);
                return html;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al construir cuerpo del correo");
                return $@"
                    <html>
                    <body>
                        <h1>🚨 HOT ALERT</h1>
                        <p><strong>Atención #{atencion.Id}</strong></p>
                        <p><strong>NPS Crítico:</strong> {alertacargada.Nota}/10</p>
                        <p><strong>Comentario:</strong> {alertacargada.Mensaje ?? "Sin comentario"}</p>
                        <p><strong>Error al generar el correo completo:</strong> {ex.Message}</p>
                    </body>
                    </html>";
            }
        }

        private string ConstruirTablaRespuestas(List<Respuesta>? respuestas)
        {
            if (respuestas == null || !respuestas.Any())
            {
                return "<p>No hay respuestas disponibles</p>";
            }
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("<table class='answers-table'>");
                sb.AppendLine("<thead><tr><th>Pregunta</th><th>Respuesta</th><th>Indicador</th></tr></thead>");
                sb.AppendLine("<tbody>");
                var respuestas_ordenadas = respuestas
                    .Where(a => a != null)
                    .OrderBy(a => a.IdPregunta)
                    .ToList();
                foreach (var answer in respuestas_ordenadas)
                {
                    string respuesta = ObtenerRespuestaSegura(answer);
                    sb.AppendLine("<tr>");
                    sb.AppendLine($"<td>P{answer.IdPreguntaNavigation.Numero}</td>");
                    sb.AppendLine($"<td>{respuesta}</td>");
                    sb.AppendLine($"<td>{(answer.IdIndicadorNavigation ?? new Indicador() { Nombre = "N/A"}).Nombre}</td>");
                    sb.AppendLine("</tr>");
                }
                sb.AppendLine("</tbody></table>");
                return sb.ToString();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al construir tabla de respuestas");
                return $"<p>Error al mostrar respuestas: {ex.Message}</p>";
            }
        }

        private string ConstruirRespuestaFila(List<Respuesta>? respuestas, bool esVentas, Concesionario concesionario)
        {
            var sb = new StringBuilder();
            string concesionarioLocal = $"{concesionario.Nombre} {concesionario.Localidad}";
            List<PreguntaEncuesta> preguntas = new List<PreguntaEncuesta>();
            if (esVentas)
            {
                preguntas = new List<PreguntaEncuesta>
                {
                    new PreguntaEncuesta { Id = 1, Columna = "A", TextoPregunta = "¿Ha participado en todo el proceso de la compra de su nuevo CAMION/ BUS HINO? Desde la atención inicial por el asesor de ventas hasta el momento que le hicieron la entrega del vehículo.\n\n(EN CASO DIGA NO:) DESPEDIDA: Gracias por su respuesta. En este caso, ya que usted no participó en todo el proceso de compra de su vehículo Hino, daremos por finalizada la encuesta. Le agradecemos sinceramente el tiempo que nos brindó. ¡Que tenga un muy buen día!" },
                    new PreguntaEncuesta { Id = 2, Columna = "1", TextoPregunta = "En una escala del 0 al 10, donde 0 significa NO lo recomendaría y 10 significa SI lo recomendaría, ¿qué tan probable es que recomiende el concesionario CONCESIONARIO_LOCAL a un amigo o familiar para comprar un vehículo Hino?" },
                    new PreguntaEncuesta { Id = 3, Columna = "1.1", TextoPregunta = "¿Podría contarnos qué fue lo mejor de su experiencia con el concesionario?" },
                    new PreguntaEncuesta { Id = 4, Columna = "1.2", TextoPregunta = "Nos brindó una calificación intermedia. Nos gustaría saber ¿Qué podríamos mejorar para que su experiencia sea aún mejor y nos recomiende con total confianza?" },
                    new PreguntaEncuesta { Id = 5, Columna = "1.3", TextoPregunta = "¿Nos podría comentar cuál fue el principal motivo por el que su experiencia con el concesionario no cumplió sus expectativas?" },
                    new PreguntaEncuesta { Id = 6, Columna = "2A", TextoPregunta = "Ahora, queremos conocer su experiencia con el asesor de ventas. ¿Qué tan satisfecho se encuentra con la cortesía y amabilidad del asesor?" },
                    new PreguntaEncuesta { Id = 7, Columna = "2B", TextoPregunta = "¿Qué tan satisfecho se encuentra con la explicación del asesor de venta sobre las características técnicas del modelo consultado?" },
                    new PreguntaEncuesta { Id = 8, Columna = "2C", TextoPregunta = "¿Qué tan satisfecho se encuentra con la comunicación sobre el avance del proceso de entrega de su vehículo?" },
                    new PreguntaEncuesta { Id = 9, Columna = "3", TextoPregunta = "¿Qué sugerencias tiene para mejorar la atención de su asesor de ventas? (PREGUNTA OPCIONAL)" },
                    new PreguntaEncuesta { Id = 10, Columna = "4A", TextoPregunta = "Ahora cuéntenos qué tan satisfecho se encuentra con los aspectos del proceso de entrega de su vehículo. ¿Qué tan satisfecho se encuentra con el cumplimiento de la fecha y hora acordada para la entrega?" },
                    new PreguntaEncuesta { Id = 11, Columna = "4B", TextoPregunta = "¿Qué tan satisfecho se encuentra con el cumplimiento de las condiciones acordadas con el vendedor durante la venta?" },
                    new PreguntaEncuesta { Id = 12, Columna = "4C", TextoPregunta = "¿Qué tan satisfecho se encuentra con la claridad de la información sobre garantía y mano de obra gratuita para los primeros mantenimientos?" },
                    new PreguntaEncuesta { Id = 13, Columna = "5", TextoPregunta = "¿Qué sugerencias tiene para mejorar la entrega de su vehículo en el concesionario? (PREGUNTA OPCIONAL)" },
                    new PreguntaEncuesta { Id = 14, Columna = "6", TextoPregunta = "Durante su proceso de compra, ¿le ofrecieron algún producto de la cadena de valor? ¿Financiamiento Hino MAF, Hino Connect y Hino Value?" },
                    new PreguntaEncuesta { Id = 15, Columna = "7", TextoPregunta = "Con el fin de que Hino lo atienda cada vez mejor y de ser el caso solucionar lo que haya ocurrido en su visita, le agradeceríamos nos de su autorización para que Toyota del Perú S.A. y el concesionario que lo atendió puedan acceder a la información proporcionada y comunicarse con Ud. SÓLO si fuera necesario. ¿Está de acuerdo?" }
                };
            }
            else
            {
                preguntas = new List<PreguntaEncuesta>
                {
                    new PreguntaEncuesta { Id = 1, Columna = "A", TextoPregunta = "Por favor indique, ¿Ud. mismo llevó el vehículo al concesionario CONCESIONARIO_LOCAL para el servicio el día Fecha_Servicio y de igual manera lo recogió?" },
                    new PreguntaEncuesta { Id = 2, Columna = "1", TextoPregunta = "Pensando en toda su experiencia con el servicio, en una escala del 0 al 10, donde 0 significa NO lo recomendaría y 10 significa SI lo recomendaría, ¿qué tan probable es que recomiende el Concesionario CONCESIONARIO_LOCAL a un amigo o familiar?" },
                    new PreguntaEncuesta { Id = 3, Columna = "1.1", TextoPregunta = "¿Podría contarnos qué fue lo mejor de su experiencia con el concesionario?" },
                    new PreguntaEncuesta { Id = 4, Columna = "1.2", TextoPregunta = "Nos brindó una calificación intermedia. Nos gustaría saber ¿Qué podríamos mejorar para que su experiencia sea aún mejor y nos recomiende con total confianza?" },
                    new PreguntaEncuesta { Id = 5, Columna = "1.3", TextoPregunta = "¿Nos podría comentar cuál fue el principal motivo por el que su experiencia con el concesionario no cumplió sus expectativas?" },
                    new PreguntaEncuesta { Id = 6, Columna = "2", TextoPregunta = "En una escala del 1 al 10, donde 1 es \"totalmente insatisfecho\" y 10 \"totalmente satisfecho\", si programó una cita, ¿qué tan satisfecho se encuentra con la facilidad para programar su cita con el concesionario?" },
                    new PreguntaEncuesta { Id = 7, Columna = "3", TextoPregunta = "Continuamos con la misma escala, ¿Qué tan satisfecho se encuentra con la atención del Asesor de Servicio?" },
                    new PreguntaEncuesta { Id = 8, Columna = "3.1", TextoPregunta = "¿Cuáles son las razones por las cuales Ud. no se encuentra Totalmente Satisfecho?" },
                    new PreguntaEncuesta { Id = 9, Columna = "4", TextoPregunta = "Ahora hablaremos del proceso de recepción del vehículo...\n¿Qué tan satisfecho se encuentra con la recepción del vehículo en el concesionario?" },
                    new PreguntaEncuesta { Id = 10, Columna = "4.1", TextoPregunta = "¿Qué deberíamos mejorar con la recepción del vehículo?" },
                    new PreguntaEncuesta { Id = 11, Columna = "5", TextoPregunta = "Ahora, sobre el servicio de (TIPO_servicio = 1 insertar texto \"mantenimiento\" / Tipo_servicio = 2 insertar texto \"reparación\") que se realizó… y usando la misma escala del 1 al 10 ¿Qué tan satisfecho está con la calidad del trabajo realizado?" },
                    new PreguntaEncuesta { Id = 12, Columna = "5.1", TextoPregunta = "Ahora, sobre el servicio de (TIPO_servicio)..." },
                    new PreguntaEncuesta { Id = 13, Columna = "6", TextoPregunta = "Ahora hablaremos de la entrega del vehículo...\n¿Qué tan satisfecho se encuentra con la entrega de su vehículo?" },
                    new PreguntaEncuesta { Id = 14, Columna = "6.1", TextoPregunta = "¿Cuáles son las razones por las que no quedó totalmente satisfecho con la entrega del vehículo luego del servicio?" },
                    new PreguntaEncuesta { Id = 15, Columna = "7", TextoPregunta = "Usando la misma escala del 1 al 10, ¿Qué tan satisfecho se encuentra con las instalaciones del concesionario?" },
                    new PreguntaEncuesta { Id = 16, Columna = "8", TextoPregunta = "Con el fin de que Hino lo atienda cada vez mejor... ¿Está de acuerdo?" }
                };
            }
            respuestas = respuestas ?? new List<Respuesta>();
            foreach (PreguntaEncuesta pregunta in preguntas.OrderBy(s => s.Id))
            {
                Respuesta? answer = respuestas.FirstOrDefault(a => a.IdPreguntaNavigation.Numero == pregunta.Columna);
                if (answer == null)
                {
                    answer = new Respuesta();
                }
                string respuesta = ObtenerRespuestaSegura(answer);
                string questionText = pregunta.TextoPregunta?.Replace("CONCESIONARIO_LOCAL", concesionarioLocal) ?? "";

                sb.AppendLine($@"
                <tr>
                    <td><strong>{pregunta.Columna}.</strong> {pregunta.TextoPregunta}</td>
                    <td>{respuesta}</td>
                </tr>");
            }
            return sb.ToString();
        }

        private string ObtenerRespuestaSegura(Respuesta? respuesta)
        {
            if (respuesta == null) return "";

            if (respuesta.RespuestaTexto == "True" || respuesta.RespuestaTexto == "False")
            {
                return respuesta.RespuestaTexto == "True" ? "Sí" : "No";
            }
            else
            {
                return string.IsNullOrEmpty(respuesta.RespuestaTexto) ? "" : respuesta.RespuestaTexto;
            }
        }

        public async Task<string> BuscarEstadoAsync(int id)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            Respuesta? respuesta_confirmacion = await _context.Respuesta.FirstOrDefaultAsync(r => (r.IdPregunta == 15 || r.IdPregunta == 31) && r.IdEncuesta == id); 
            bool respondido = respuesta_confirmacion != null
                        && bool.TryParse(respuesta_confirmacion.RespuestaTexto, out bool parsed)
                        && parsed;
            if (!respondido)
            {
                return "No contactar";
            }
            else
            {
                HotAlert? alerta = await _context.HotAlert
                    .Include(r => r.IdRespuestaNavigation)
                    .FirstOrDefaultAsync(a => a.IdRespuestaNavigation.IdEncuesta == id);
                if(alerta == null)
                {
                    return "No contactar";
                }
                if(string.IsNullOrEmpty(alerta.Justificacion))
                {
                    return "Pendiente";
                }
                else
                {
                    return "Atendido";
                }
            }
        }

        #endregion
    }

    public class PreguntaEncuesta
    {
        public int Id { get; set; }
        public string? Columna { get; set; }
        public string? TextoPregunta { get; set; }
    }
}
