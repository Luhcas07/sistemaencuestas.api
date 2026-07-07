using System.Globalization;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.services.Interfaces;
using webapi.utils.Interfaces;

namespace webapi.services.Services
{
    public class KpiService(IKpiRepository kpiRepository, IEncuestaRepository encuestaRepository, IEtiquetaUtil etiquetaUtil) : IKpiService
    {
        private readonly IKpiRepository _kpiRepository = kpiRepository;

        private readonly IEncuestaRepository _encuestaRepository = encuestaRepository;

        private readonly IEtiquetaUtil _etiquetaUtil = etiquetaUtil;

        public async Task<KpiAsesorResponse> ObtenerKpisAsesorAsync(KpiAsesorRequest request)
        {
            IEnumerable<KpiCsAsesor> listaasesor = await _kpiRepository.ListarKpisCsAsesorAsync(request);
            IEnumerable<KpiCsEntrega> listaentrega = await _kpiRepository.ListarKpisCsEntregaAsync(request);
            IEnumerable<KpiCsIndicadorAsesor> listaindicadoresasesor = await _kpiRepository.ListarKpiIndicadoresCsAsesorAsync(request);
            IEnumerable<KpiCsIndicadorEntrega> listaindicadoresentrega = await _kpiRepository.ListarKpiIndicadoresCsEntregaAsync(request);
            return new KpiAsesorResponse()
            {
                GraficoBarraAsesorCS = ObtenerListaBarraCsAsesor(listaasesor, request.Periodos),
                GraficoBarraEntregaCS = ObtenerListaBarraCsEntrega(listaentrega, request.Periodos),
                TablaIndicadorAsesorCs = ObtenerListaIndicadorCsAsesor(listaindicadoresasesor),
                TablaIndicadorEntregaCs = ObtenerListaIndicadorCsEntrega(listaindicadoresentrega),
                GraficosBarraIndicadorAsesorCs = ObtenerListaGraficoBarraCsAsesor(listaindicadoresasesor, request.Periodos),
                GraficosBarraIndicadorEntregaCs = ObtenerListaGraficoBarraCsEntrega(listaindicadoresentrega, request.Periodos)
            };
        }

        public async Task<KpiConcesionarioResponse> ObtenerKpisConcesionarioAsync(KpiConcesionarioRequest request)
        {
            IEnumerable<KpiCsConcesionario> lista = await _kpiRepository.ListarKpisCsConcesionarioAsync(request);
            IEnumerable<KpiCsIndicadorConcesionario> listaindicadores = await _kpiRepository.ListarKpiIndicadoresCsConcesionarioAsync(request);
            IEnumerable<KpiNpsConcesionario> listanps = await _kpiRepository.ListarKpisNpsConcesionarioAsync(request);
            IEnumerable<Encuesta> encuestas = await _encuestaRepository.ListarAsync(request);
            return new KpiConcesionarioResponse()
            {
                GraficoBarraConcesionarioCS = ObtenerListaBarraCsConcesionario(lista, request.Periodos),
                CalculadoConcesionarioCS = ObtenerCsConcesionario(lista),
                IndicadorTablaConcesionarioCs = ObtenerListaIndicadorCsConcesionario(listaindicadores),
                GraficoBarraConcesionarioNPS = ObtenerListaBarraNpsConcesionario(listanps, request.Periodos),
                PieConcesionarioNPS = ObtenerListaNpsConcesionario(listanps),
                GraficosBarraIndicadorConcesionarioCs = ObtenerListaGraficoBarraCsConcesionario(listaindicadores, request.Periodos)
            };
        }

        #region Métodos Privados

        private List<BarraResponse> ObtenerListaBarraCsAsesor(IEnumerable<KpiCsAsesor> lista, List<PeriodoRequest> periodos)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            var cultureEs = new CultureInfo("es-ES");
            foreach (PeriodoRequest periodo in periodos)
            {
                string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                IEnumerable<KpiCsAsesor> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                        && kpi.Mes >= periodo.Meses.First()
                                                                        && kpi.Mes <= periodo.Meses.Last());
                if(lista_periodo.Any())
                {
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = lista_periodo.Sum(kpi => kpi.Cantidad),
                        Etiqueta = etiqueta,
                        Valor = lista_periodo.Count() <= 0 || lista_periodo.Sum(kpi => kpi.Cantidad) <= 0 ? 0 : lista_periodo.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / lista_periodo.Sum(kpi => kpi.Cantidad)
                    });
                }
                else
                {
                    respuesta.Add(new BarraResponse()
                    {
                        Etiqueta = etiqueta,
                        Cantidad = 0,
                        Valor = 0
                    });
                }
            }
            return respuesta;
        }

        private List<BarraResponse> ObtenerListaBarraCsEntrega(IEnumerable<KpiCsEntrega> lista, List<PeriodoRequest> periodos)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            var cultureEs = new CultureInfo("es-ES");
            foreach (PeriodoRequest periodo in periodos)
            {
                string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                IEnumerable<KpiCsEntrega> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                        && kpi.Mes >= periodo.Meses.First()
                                                                        && kpi.Mes <= periodo.Meses.Last());
                if (lista_periodo.Any())
                {
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = lista_periodo.Sum(kpi => kpi.Cantidad),
                        Etiqueta = etiqueta,
                        Valor = lista_periodo.Count() <= 0 || lista_periodo.Sum(kpi => kpi.Cantidad) <= 0 ? 0 : lista_periodo.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / lista_periodo.Sum(kpi => kpi.Cantidad)
                    });
                }
                else
                {
                    respuesta.Add(new BarraResponse()
                    {
                        Etiqueta = etiqueta,
                        Cantidad = 0,
                        Valor = 0
                    });
                }
            }
            return respuesta;
        }

        private List<IndicadorResponse> ObtenerListaIndicadorCsAsesor(IEnumerable<KpiCsIndicadorAsesor> lista)
        {
            return lista
                .GroupBy(kpi => kpi.IdIndicadorNavigation)
                .Select(grupo => new IndicadorResponse(grupo.Key)
                {
                    Cantidad = grupo.Sum(k => k.Cantidad),
                    Valor = grupo.Count() <= 0 || grupo.Sum(k => k.Cantidad) <= 0 ? 0 : grupo.Sum(k => k.Cantidad * k.CsCalculado) / grupo.Sum(k => k.Cantidad)
                })
                .OrderBy(kpi => kpi.Nombre)
                .ToList();
        }

        private List<IndicadorResponse> ObtenerListaIndicadorCsEntrega(IEnumerable<KpiCsIndicadorEntrega> lista)
        {
            return lista
                .GroupBy(kpi => kpi.IdIndicadorNavigation)
                .Select(grupo => new IndicadorResponse(grupo.Key)
                {
                    Cantidad = grupo.Sum(k => k.Cantidad),
                    Valor = grupo.Count() <= 0 || grupo.Sum(k => k.Cantidad) <= 0 ? 0 : grupo.Sum(k => k.Cantidad * k.CsCalculado) / grupo.Sum(k => k.Cantidad)
                })
                .OrderBy(kpi => kpi.Nombre)
                .ToList();
        }

        private List<List<BarraResponse>> ObtenerListaGraficoBarraCsAsesor(IEnumerable<KpiCsIndicadorAsesor> lista, List<PeriodoRequest> periodos)
        {
            var cultureEs = new CultureInfo("es-ES");
            List<List<BarraResponse>> respuesta = new List<List<BarraResponse>>();
            var lista_indicadores = lista
                .GroupBy(kpi => kpi.IdIndicadorNavigation)
                .Select(grupo => new
                {
                    grupo.Key,
                    Lista = grupo.AsEnumerable()
                })
                .ToList();
            foreach (var indicadorkpi in lista_indicadores)
            {
                List<BarraResponse> lista_barra = new List<BarraResponse>();
                foreach (PeriodoRequest periodo in periodos)
                {
                    BarraResponse barra = new BarraResponse();
                    string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                    IEnumerable<KpiCsIndicadorAsesor> lista_indicador = indicadorkpi.Lista
                        .Where(kpi => kpi.Anio == periodo.Anio 
                                    && kpi.Mes >= periodo.Meses.First() 
                                    && kpi.Mes <= periodo.Meses.Last() 
                        );
                    if (lista_indicador.Any())
                    {
                        lista_barra.Add(new BarraResponse()
                        {
                            Titulo = indicadorkpi.Key.Nombre,
                            Etiqueta = etiqueta,
                            Cantidad = lista_indicador.Sum(i => i.Cantidad),
                            Valor = lista_indicador.Count() <= 0 || lista_indicador.Sum(i => i.Cantidad) <= 0 ? 0 : lista_indicador.Sum(i => i.Cantidad * i.CsCalculado) / lista_indicador.Sum(i => i.Cantidad)
                        });
                    }
                    else
                    {
                        lista_barra.Add(new BarraResponse()
                        {
                            Titulo = indicadorkpi.Key.Nombre,
                            Valor = 0,
                            Cantidad= 0,
                            Etiqueta= etiqueta,
                        });
                    }
                }
                respuesta.Add(lista_barra);
            }
            return respuesta;
        }

        private List<List<BarraResponse>> ObtenerListaGraficoBarraCsEntrega(IEnumerable<KpiCsIndicadorEntrega> lista, List<PeriodoRequest> periodos)
        {
            var cultureEs = new CultureInfo("es-ES");
            List<List<BarraResponse>> respuesta = new List<List<BarraResponse>>();
            var lista_indicadores = lista
                .GroupBy(kpi => kpi.IdIndicadorNavigation)
                .Select(grupo => new
                {
                    grupo.Key,
                    Lista = grupo.AsEnumerable()
                })
                .ToList();
            foreach (var indicadorkpi in lista_indicadores)
            {
                List<BarraResponse> lista_barra = new List<BarraResponse>();
                foreach (PeriodoRequest periodo in periodos)
                {
                    BarraResponse barra = new BarraResponse();
                    string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                    IEnumerable<KpiCsIndicadorEntrega> lista_indicador = indicadorkpi.Lista
                        .Where(kpi => kpi.Anio == periodo.Anio 
                                    && kpi.Mes >= periodo.Meses.First() 
                                    && kpi.Mes <= periodo.Meses.Last() 
                        );
                    if (lista_indicador.Any())
                    {
                        lista_barra.Add(new BarraResponse()
                        {
                            Titulo = indicadorkpi.Key.Nombre,
                            Etiqueta = etiqueta,
                            Cantidad = lista_indicador.Sum(i => i.Cantidad),
                            Valor = lista_indicador.Count() <= 0 || lista_indicador.Sum(i => i.Cantidad) <= 0 ? 0 : lista_indicador.Sum(i => i.Cantidad * i.CsCalculado) / lista_indicador.Sum(i => i.Cantidad)
                        });
                    }
                    else
                    {
                        lista_barra.Add(new BarraResponse()
                        {
                            Titulo = indicadorkpi.Key.Nombre,
                            Valor = 0,
                            Cantidad= 0,
                            Etiqueta= etiqueta,
                        });
                    }
                }
                respuesta.Add(lista_barra);
            }
            return respuesta;
        }

        private List<BarraResponse> ObtenerListaBarraCsConcesionario(IEnumerable<KpiCsConcesionario> lista, List<PeriodoRequest> periodos)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            var cultureEs = new CultureInfo("es-ES");
            foreach (PeriodoRequest periodo in periodos)
            {
                string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                IEnumerable<KpiCsConcesionario> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                        && kpi.Mes >= periodo.Meses.First()
                                                                        && kpi.Mes <= periodo.Meses.Last());
                if (lista_periodo.Any())
                {
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = lista_periodo.Sum(kpi => kpi.Cantidad),
                        Etiqueta = etiqueta,
                        Valor = lista_periodo.Count() <= 0 || lista_periodo.Sum(kpi => kpi.Cantidad) <= 0 ? 0 : lista_periodo.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / lista_periodo.Sum(kpi => kpi.Cantidad)
                    });
                }
                else
                {
                    respuesta.Add(new BarraResponse()
                    {
                        Etiqueta = etiqueta,
                        Cantidad = 0,
                        Valor = 0
                    });
                }
            }
            return respuesta;
        }

        private List<BarraResponse> ObtenerListaBarraNpsConcesionario(IEnumerable<KpiNpsConcesionario> lista, List<PeriodoRequest> periodos)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            var cultureEs = new CultureInfo("es-ES");
            foreach (PeriodoRequest periodo in periodos)
            {
                string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                IEnumerable<KpiNpsConcesionario> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                        && kpi.Mes >= periodo.Meses.First()
                                                                        && kpi.Mes <= periodo.Meses.Last());
                if (lista_periodo.Any())
                {
                    int promotores = lista_periodo.Sum(kpi => kpi.CantidadPromotor) ?? 0;
                    int neutrales = lista_periodo.Sum(kpi => kpi.CantidadNeutral) ?? 0;
                    int detractores = lista_periodo.Sum(kpi => kpi.CantidadDetractor) ?? 0;
                    decimal npscalculado = 0;
                    if (promotores + neutrales + detractores > 0)
                    {
                        npscalculado = promotores - detractores < 0 ? 0 : (decimal)(promotores - detractores) / (promotores + neutrales + detractores);
                    }
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = promotores + neutrales + detractores,
                        Etiqueta = etiqueta,
                        Valor = npscalculado
                    });
                }
                else
                {
                    respuesta.Add(new BarraResponse()
                    {
                        Etiqueta = etiqueta,
                        Cantidad = 0,
                        Valor = 0
                    });
                }
            }
            return respuesta;
        }

        private List<IndicadorResponse> ObtenerListaIndicadorCsConcesionario(IEnumerable<KpiCsIndicadorConcesionario> lista)
        {
            return lista
                .GroupBy(kpi => kpi.IdIndicadorNavigation)
                .Select(grupo => new IndicadorResponse(grupo.Key)
                {
                    Cantidad = grupo.Sum(k => k.Cantidad),
                    Valor = grupo.Count() <= 0 || grupo.Sum(k => k.Cantidad) <= 0 ? 0 : grupo.Sum(k => k.Cantidad * k.CsCalculado) / grupo.Sum(k => k.Cantidad)
                })
                .OrderBy(kpi => kpi.Nombre)
                .ToList();
        }

        private List<PieResponse> ObtenerListaNpsConcesionario(IEnumerable<KpiNpsConcesionario> lista)
        {
            int promotores = lista.Sum(kpi => kpi.CantidadPromotor) ?? 0;
            int neutrales = lista.Sum(kpi => kpi.CantidadNeutral) ?? 0;
            int detractores = lista.Sum(kpi => kpi.CantidadDetractor) ?? 0;
            int total = promotores + neutrales + detractores;
            return [
                new PieResponse(){
                    Etiqueta = "Promotores",
                    Valor = total > 0 ? (decimal)(promotores * 1.0 / total) : 0,
                    Color = "#48c78e"
                },
                new PieResponse(){
                    Etiqueta = "Neutros",
                    Valor = total > 0 ? (decimal)(neutrales * 1.0 / total) : 0,
                    Color = "#f5f5f5"
                },
                new PieResponse(){
                    Etiqueta = "Detractores",
                    Valor = total > 0 ? (decimal)(detractores * 1.0 / total) : 0,
                    Color = "#f14668"
                }
            ]; 
        }

        private decimal ObtenerCsConcesionario(IEnumerable<KpiCsConcesionario> lista)
        {
            return lista.Count() <= 0 || lista.Sum(kpi => kpi.Cantidad) <= 0 ? 0 : lista.Sum(kpi => kpi.CsCalculado * kpi.Cantidad) / lista.Sum(kpi => kpi.Cantidad);
        }

        private List<List<BarraResponse>> ObtenerListaGraficoBarraCsConcesionario(IEnumerable<KpiCsIndicadorConcesionario> lista, List<PeriodoRequest> periodos)
        {
            var cultureEs = new CultureInfo("es-ES");
            List<List<BarraResponse>> respuesta = new List<List<BarraResponse>>();
            var lista_indicadores = lista
                .GroupBy(kpi => kpi.IdIndicadorNavigation)
                .Select(grupo => new
                {
                    grupo.Key,
                    Lista = grupo.AsEnumerable()
                })
                .ToList();
            foreach (var indicadorkpi in lista_indicadores)
            {
                List<BarraResponse> lista_barra = new List<BarraResponse>();
                foreach (PeriodoRequest periodo in periodos)
                {
                    BarraResponse barra = new BarraResponse();
                    string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                    IEnumerable<KpiCsIndicadorConcesionario> lista_indicador = indicadorkpi.Lista
                        .Where(kpi => kpi.Anio == periodo.Anio
                                    && kpi.Mes >= periodo.Meses.First()
                                    && kpi.Mes <= periodo.Meses.Last()
                        );
                    if (lista_indicador.Any())
                    {
                        lista_barra.Add(new BarraResponse()
                        {
                            Titulo = indicadorkpi.Key.Nombre,
                            Etiqueta = etiqueta,
                            Cantidad = lista_indicador.Sum(i => i.Cantidad),
                            Valor = lista_indicador.Count() <= 0 || lista_indicador.Sum(i => i.Cantidad) <= 0 ? 0 : lista_indicador.Sum(i => i.Cantidad * i.CsCalculado) / lista_indicador.Sum(i => i.Cantidad)
                        });
                    }
                    else
                    {
                        lista_barra.Add(new BarraResponse()
                        {
                            Titulo = indicadorkpi.Key.Nombre,
                            Valor = 0,
                            Cantidad = 0,
                            Etiqueta = etiqueta,
                        });
                    }
                }
                respuesta.Add(lista_barra);
            }
            return respuesta;
        }

        #endregion
    }
}
