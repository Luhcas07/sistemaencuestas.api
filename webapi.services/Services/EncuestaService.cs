using System.Globalization;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.services.Interfaces;
using webapi.utils.Interfaces;

namespace webapi.services.Services
{
    public class EncuestaService(IEncuestaRepository encuestaRepository, IEtiquetaUtil etiquetaUtil) : IEncuestaService
    {
        private readonly IEncuestaRepository _encuestaRepository = encuestaRepository;

        private readonly IEtiquetaUtil _etiquetaUtil = etiquetaUtil;

        public async Task AgregarAsync(AddEncuestaRequest request)
        {
            try
            {
                if (request == null)
                {
                    throw new Exception("La encuesta no puede estar vacío.");
                }
                await _encuestaRepository.AgregarAsync(request);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<EncuestaResponse> BuscarAsync(int id)
        {
            try
            {
                Encuesta? encuesta = await _encuestaRepository.BuscarAsync(id);
                if (encuesta == null)
                {
                    throw new Exception("Encuesta no encontrada.");
                }
                return new EncuestaResponse(encuesta);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task EliminarAsync(int id)
        {
            try
            {
                await _encuestaRepository.EliminarAsync(id);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task JustificarAsync(JustificacionRequest request)
        {
            try
            {
                if (request == null)
                {
                    throw new Exception("La justificación no puede estar vacío.");
                }
                await _encuestaRepository.JustificarAsync(request);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<ListResponse<EncuestaResponse>> ListarAsync(ListEncuestaRequest request)
        {
            try
            {
                int total = 0;
                IEnumerable<Encuesta> listacompleta = await _encuestaRepository.ListarAsync(request);
                if (request.EsNeutro.HasValue)
                {
                    listacompleta = listacompleta.Where(e =>
                    {
                        var respuestaNps = e.Respuesta?.FirstOrDefault(r => r.EsNps);
                        if (respuestaNps == null) return false;
                        return int.TryParse(respuestaNps.RespuestaTexto, out int valor) && (request.EsNeutro.Value == valor > 6);
                    });
                }
                total = listacompleta.Count();
                IEnumerable<Encuesta> listarespuesta = listacompleta.Skip((request.Pagina - 1) * request.TamanioPagina).Take(request.TamanioPagina);
                List<EncuestaResponse> respuesta = new List<EncuestaResponse>();
                foreach (Encuesta encuesta in listarespuesta)
                {
                    HotAlert? alerta = await _encuestaRepository.BuscarHotAlertAsync(encuesta.Id);
                    string estado = await _encuestaRepository.BuscarEstadoAsync(encuesta.Id);
                    respuesta.Add(new EncuestaResponse(encuesta)
                    {
                        Alerta = alerta != null ? new HotAlertResponse(alerta) : null,
                        Estado = estado,
                    });
                }
                return new ListResponse<EncuestaResponse>()
                {
                    Lista = respuesta,
                    Pagina = request.Pagina,
                    Total = total,
                };
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<List<BarraApiladaResponse>> ListarBarraApiladaAsync(ListEncuestaRequest request)
        {
            List<BarraApiladaResponse> respuesta = new List<BarraApiladaResponse>();
            try
            {
                var cultureEs = new CultureInfo("es-ES");
                IEnumerable<Respuesta> listacompleta = await _encuestaRepository.ListarRespuestasNpsAsync(request);
                if (request.EsNeutro.HasValue)
                {
                    listacompleta = listacompleta.Where(r =>
                    {
                        return int.TryParse(r.RespuestaTexto, out int valor) && (request.EsNeutro.Value == valor > 6);
                    });
                }
                var grupos_meses = listacompleta.GroupBy(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas" && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega.HasValue
                                                            ? r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega.Value.Month
                                                            : r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios" && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura.HasValue 
                                                            ? r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura.Value.Month : request.Anio)
                    .Select(r => new
                    {
                        r.Key,
                        Respuestas = r.ToList()
                    });
                foreach (var grupo_mes in grupos_meses)
                {
                    PeriodoRequest periodo = new PeriodoRequest()
                    {
                        Anio = request.Anio,
                        Meses = [grupo_mes.Key]
                    };
                    BarraApiladaResponse barra = new BarraApiladaResponse()
                    {
                        BarraPilas = new List<PilaResponse>(),
                        Etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs)
                    };
                    IEnumerable<Respuesta> respuestas_nps = grupo_mes.Respuestas;
                    int neutros = respuestas_nps.Count(r => r.TipoCliente == "N");
                    int detractores = respuestas_nps.Count(r => r.TipoCliente == "D");
                    if(neutros > 0)
                    {
                        barra.BarraPilas.Add(new PilaResponse()
                        {
                            Etiqueta = "Neutrales",
                            Valor = neutros
                        });
                    }
                    if(detractores > 0)
                    {
                        barra.BarraPilas.Add(new PilaResponse()
                        {
                            Etiqueta = "Detractores",
                            Valor = detractores
                        });
                    }
                    if(detractores + neutros > 0)
                    {
                        respuesta.Add(barra);
                    }
                }
                return respuesta;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<List<RespuestaResponse>> ListarRespuestasAsync(int idencuesta)
        {
            try
            {
                IEnumerable<Respuesta> respuestas = await _encuestaRepository.ListarRespuestasAsync(idencuesta);
                return respuestas
                    .Select(r => new RespuestaResponse(r))
                    .ToList();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task ModificarAsync(UpdateEncuestaRequest request)
        {
            try
            {
                if (request == null)
                {
                    throw new Exception("La encuesta no puede estar vacío.");
                }
                await _encuestaRepository.ModificarAsync(request);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
    }
}
