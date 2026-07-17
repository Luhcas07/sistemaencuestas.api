using ClosedXML.Excel;
using DocumentFormat.OpenXml.Drawing.Charts;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using Microsoft.Graph.Models.Security;
using Newtonsoft.Json;
using SkiaSharp;
using System.Globalization;
using System.Reflection;
using webapi.entities.Dtos;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Asesor;
using webapi.entities.Dtos.Requests.Atencion;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Dtos.Requests.Encuesta;
using webapi.entities.Dtos.Requests.Kpi;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.services.Interfaces;
using webapi.utils.Interfaces;

namespace webapi.services.Services
{
    public class GestionDocumentoService(IEmpresaRepository empresaRepository, IAsesorRepository asesorRepository, IAtencionRepository atencionRepository, IEncuestaRepository encuestaRepository, IKpiRepository kpiRepository, IFiltroRepository filtroRepository, IEtiquetaUtil etiquetaUtil) : IGestionDocumentoService
    {
        private readonly Assembly _assembly = Assembly.GetExecutingAssembly() ??
                        throw new InvalidOperationException("No se pudo obtener el ensamblado");

        private readonly IEmpresaRepository _empresaRepository = empresaRepository;
        
        private readonly IAsesorRepository _asesorRepository = asesorRepository;

        private readonly IAtencionRepository _atencionRepository = atencionRepository;

        private readonly IEncuestaRepository _encuestaRepository = encuestaRepository;

        private readonly IKpiRepository _kpiRepository = kpiRepository;

        private readonly IFiltroRepository _filtroRepository = filtroRepository;

        private readonly IEtiquetaUtil _etiquetaUtil = etiquetaUtil;

        public async Task<object> CargarAtencionesAdync(CargaBaseRequest request)
        {
            try
            {
                CargaExcel carga = request.Datos ?? new CargaExcel();
                if (carga.TotalFilas == 0)
                    throw new Exception("No hay datos en el excel");
                string? proyecto = _assembly.GetName().Name
                    ?? throw new Exception("Proyecto no encontrado.");
                var (marca, estudio, area) = await CargarEntidadesBaseAsync(request);
                string archivo = $"Plantilla_Reporte_{area.Nombre}_Duplicados.xlsx";
                string ruta = $"{proyecto}.Templates.{archivo}";
                using Stream stream = _assembly.GetManifestResourceStream(ruta)
                    ?? throw new FileNotFoundException($"Plantilla '{ruta}' no encontrada.");
                XLWorkbook workbook = new XLWorkbook(stream);
                IXLWorksheet worksheet = workbook.Worksheet("Duplicados");
                List<string> concesionarios = carga.Filas
                    .Select(f => ObtenerConcesionario(f) ?? "")
                    .Where(c => !string.IsNullOrEmpty(c))
                    .Distinct()
                    .ToList() ?? new List<string>();
                List<string> codigosLocal = carga.Filas
                    .Select(f => ObtenerCodigoLocal(f) ?? "")
                    .Where(c => !string.IsNullOrEmpty(c))
                    .Distinct()
                    .ToList() ?? new List<string>();
                var seriesOt = carga.Filas
                    .Select(f => ObtenerSerieOt(f))
                    .Where(s => !string.IsNullOrEmpty(s))
                    .Select(s => s!.TrimStart('0'))
                    .Distinct()
                    .ToList();
                var concesionariosMap = await _empresaRepository
                    .BuscarConcesionariosAsync(concesionarios);
                var localesMap = await _empresaRepository
                    .BuscarLocalesAsync(codigosLocal);
                var atencionesMap = await _atencionRepository
                    .BuscarPorSeriesAsync(seriesOt);
                int indicadorDuplicado = 0;
                foreach (FilaExcel fila in carga.Filas)
                {
                    string? serieOt = ObtenerSerieOt(fila);
                    if (string.IsNullOrEmpty(serieOt))
                        throw new Exception("Estás tratando de agregar una atención sin serie o número OT.");
                    serieOt = serieOt.TrimStart('0');
                    string? nombreConcesionario = ObtenerConcesionario(fila);
                    if (!concesionariosMap.TryGetValue(nombreConcesionario ?? "", out Concesionario? concesionario)
                        || concesionario.IdMarca != request.IdMarca)
                        continue;
                    string? codigoLocal = ObtenerCodigoLocal(fila);
                    if (!localesMap.TryGetValue(codigoLocal ?? "", out Localidad? localidad)
                        || localidad.IdConcesionario != concesionario.Id)
                        continue;
                    string? dniNombreAsesor = ObtenerDniNombreAsesor(fila);
                    if (string.IsNullOrEmpty(dniNombreAsesor))
                        continue;
                    string? fecha = ObtenerFecha(fila);
                    DateTime fechaConvertida = ConvertirFechaExcel(fecha) ?? DateTime.UtcNow;
                    string? serie = area.Nombre == "Ventas" ? serieOt : null;
                    string? numeroOt = area.Nombre == "Servicios" ? serieOt : null;
                    DatosAtencionFila datos = ExtraerDatosFila(fila);
                    if (!atencionesMap.TryGetValue(serieOt, out Atencion? atencion))
                    {
                        Asesor asesor = await UpsertAsesorAsync(
                            dniNombreAsesor, fila, concesionario, area, localidad);
                        await _atencionRepository.AgregarAsync(new AddAtencionRequest
                        {
                            Cliente = datos.Cliente,
                            Telefono1 = datos.Telefono1,
                            Telefono2 = datos.Telefono2,
                            Contacto = datos.Contacto,
                            Placa = datos.Placa,
                            Modelo = datos.Modelo,
                            AnioFabricacion = datos.AnioFab,
                            Descripcion = datos.Descripcion,
                            TipoOt = datos.TipoOt,
                            TipoOt1 = datos.TipoOt,
                            Odometro = datos.Odometro,
                            Serie = serie,
                            NumeroOt = numeroOt,
                            IdAsesor = asesor.Id,
                            IdArea = area.Id,
                            IdConcesionario = concesionario.Id,
                            IdLocalidad = localidad.Id,
                            IdEstudio = estudio.Id,
                            IdMarca = marca.Id,
                            FechaApertura = area.Nombre == "Servicios" ? fechaConvertida : null,
                            FechaEntrega = area.Nombre == "Ventas" ? fechaConvertida : null
                        });
                    }
                    else
                    {
                        bool mismoMes = (atencion.FechaEntrega.HasValue &&
                                         fechaConvertida.Month == atencion.FechaEntrega.Value.Month &&
                                         fechaConvertida.Year == atencion.FechaEntrega.Value.Year)
                                     || (atencion.FechaApertura.HasValue &&
                                         fechaConvertida.Month == atencion.FechaApertura.Value.Month &&
                                         fechaConvertida.Year == atencion.FechaApertura.Value.Year);
                        if (atencion.IdEstadoAtencion != 1 && mismoMes)
                        {
                            Asesor asesor = await UpsertAsesorAsync(
                                dniNombreAsesor, fila, concesionario, area, localidad);
                            await _atencionRepository.ModificarAsync(new UpdateAtencionRequest
                            {
                                Id = atencion.Id,
                                Cliente = datos.Cliente,
                                Telefono1 = datos.Telefono1,
                                Telefono2 = datos.Telefono2,
                                Contacto = datos.Contacto,
                                Placa = datos.Placa,
                                Modelo = datos.Modelo,
                                AnioFabricacion = datos.AnioFab,
                                Descripcion = datos.Descripcion,
                                TipoOt = datos.TipoOt,
                                TipoOt1 = datos.TipoOt,
                                Odometro = datos.Odometro,
                                Serie = serie,
                                NumeroOt = numeroOt,
                                IdAsesor = asesor.Id,
                                FechaApertura = area.Nombre == "Servicios" ? fechaConvertida : null,
                                FechaEntrega = area.Nombre == "Ventas" ? fechaConvertida : null
                            });
                        }
                    }
                }
                using var memoryStream = new MemoryStream();
                workbook.SaveAs(memoryStream);
                byte[] excelDataDup = memoryStream.ToArray();

                return indicadorDuplicado > 0 ? excelDataDup : true;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<byte[]> DescargarReporteExcelEncuestasAsync(DescargaBaseRequest request)
        {
            try
            {
                string? proyecto = _assembly.GetName().Name;
                if (proyecto == null)
                {
                    throw new Exception("Proyecto no encontrado");
                }
                Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
                if (area == null)
                {
                    throw new Exception("Area no encontrada");
                }
                string archivo = $"Plantilla_Reporte_{area.Nombre}_2026.xlsx";
                string ruta = $"{proyecto}.Templates.{archivo}";
                using Stream? stream = _assembly.GetManifestResourceStream(ruta);
                if (stream == null)
                {
                    throw new FileNotFoundException($"Plantilla '{ruta}' no encontrada. ");
                }
                XLWorkbook workbook = new XLWorkbook(stream);
                IXLWorksheet worksheet_effective = workbook.Worksheet("Encuestas Efectivas");
                IXLWorksheet worksheet_incidents = workbook.Worksheet("Incidencias");
                IEnumerable<Encuesta> encuestas = await _encuestaRepository.ListarAsync(request);
                IEnumerable<Encuesta> encuesta_efectivas = encuestas.Where(e => e.IdAtencionNavigation.IdEstadoAtencion == 1);
                IEnumerable<Encuesta> encuesta_incidentes = encuestas.Where(e => e.IdAtencionNavigation.IdEstadoAtencion != 1);
                int fila_inicio = 3;
                foreach (Encuesta encuesta in encuesta_efectivas)
                {
                    IEnumerable<Respuesta> respuestas = await _encuestaRepository.ListarRespuestasAsync(encuesta.Id);
                    Region? region = await _empresaRepository.BuscarRegionAsync(encuesta.IdAtencionNavigation.IdLocalidadNavigation?.IdRegion ?? new Guid());
                    worksheet_effective.Cell("A" + fila_inicio).Value = encuesta.IdAtencion;
                    worksheet_effective.Cell("B" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdLocalidadNavigation?.Codigo;
                    worksheet_effective.Cell("C" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdConcesionarioNavigation.Nombre;
                    worksheet_effective.Cell("D" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdLocalidadNavigation?.Nombre;
                    worksheet_effective.Cell("E" + fila_inicio).Value = (encuesta.IdAtencionNavigation.IdConcesionarioNavigation.Nombre ?? "") + " " + (encuesta.IdAtencionNavigation.IdLocalidadNavigation?.Nombre ?? "");
                    worksheet_effective.Cell("F" + fila_inicio).Value = region?.Nombre ?? "";
                    worksheet_effective.Cell("G" + fila_inicio).Value = encuesta.IdAtencionNavigation.Cliente ?? "";
                    worksheet_effective.Cell("H" + fila_inicio).Value = encuesta.IdAtencionNavigation.Contacto ?? "";
                    worksheet_effective.Cell("I" + fila_inicio).Value = encuesta.IdAtencionNavigation.Telefono1 ?? "";
                    worksheet_effective.Cell("J" + fila_inicio).Value = encuesta.IdAtencionNavigation.Telefono2 ?? "";
                    worksheet_effective.Cell("K" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdAsesorNavigation.NombreCompleto ?? "";
                    worksheet_effective.Cell("L" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdAsesorNavigation.Dni ?? "";
                    if (area.Nombre == "Ventas")
                    {
                        worksheet_effective.Cell("M" + fila_inicio).Value = encuesta.IdAtencionNavigation.FechaEntrega.HasValue ? encuesta.IdAtencionNavigation.FechaEntrega.Value : DateTime.UtcNow;
                    }
                    else if (area.Nombre == "Servicios")
                    {
                        worksheet_effective.Cell("M" + fila_inicio).Value = encuesta.IdAtencionNavigation.FechaApertura.HasValue ? encuesta.IdAtencionNavigation.FechaApertura.Value : DateTime.UtcNow;
                    }
                    worksheet_effective.Cell("M" + fila_inicio).Style.NumberFormat.Format = "dd/MM/yyyy";
                    worksheet_effective.Cell("N" + fila_inicio).Value = encuesta.IdAtencionNavigation.Placa ?? "";
                    worksheet_effective.Cell("O" + fila_inicio).Value = encuesta.IdAtencionNavigation.Modelo ?? "";
                    worksheet_effective.Cell("P" + fila_inicio).Value = encuesta.IdAtencionNavigation.AnioFabricacion ?? "";
                    if (area.Nombre == "Ventas")
                    {
                        worksheet_effective.Cell("Q" + fila_inicio).Value = encuesta.IdAtencionNavigation.Serie ?? "";
                        worksheet_effective.Cell("R" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "A")?.RespuestaTexto == "True" ? "1" : "2";
                        string? respuesta_1 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1")?.RespuestaTexto;
                        if (int.TryParse(respuesta_1, out int respuesta_int_1))
                        {
                            worksheet_effective.Cell("S" + fila_inicio).Value = respuesta_int_1;
                            worksheet_effective.Cell("S" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("S" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("T" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1.1")?.RespuestaTexto ?? "";
                        worksheet_effective.Cell("U" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1.2")?.RespuestaTexto ?? "";
                        worksheet_effective.Cell("V" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1.3")?.RespuestaTexto ?? "";
                        string? respuesta_2a = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "2A")?.RespuestaTexto;
                        if (int.TryParse(respuesta_2a, out int respuesta_int_2a))
                        {
                            worksheet_effective.Cell("W" + fila_inicio).Value = respuesta_int_2a;
                            worksheet_effective.Cell("W" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("W" + fila_inicio).Value = "";
                        }
                        string? respuesta_2b = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "2B")?.RespuestaTexto;
                        if (int.TryParse(respuesta_2b, out int respuesta_int_2b))
                        {
                            worksheet_effective.Cell("X" + fila_inicio).Value = respuesta_int_2b;
                            worksheet_effective.Cell("X" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("X" + fila_inicio).Value = "";
                        }
                        string? respuesta_2c = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "2C")?.RespuestaTexto;
                        if (int.TryParse(respuesta_2c, out int respuesta_int_2c))
                        {
                            worksheet_effective.Cell("Y" + fila_inicio).Value = respuesta_int_2c;
                            worksheet_effective.Cell("Y" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("Y" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("Z" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "3")?.RespuestaTexto ?? "";
                        string? respuesta_4a = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "4A")?.RespuestaTexto;
                        if (int.TryParse(respuesta_4a, out int respuesta_int_4a))
                        {
                            worksheet_effective.Cell("AA" + fila_inicio).Value = respuesta_int_4a;
                            worksheet_effective.Cell("AA" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AA" + fila_inicio).Value = "";
                        }
                        string? respuesta_4b = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "4B")?.RespuestaTexto;
                        if (int.TryParse(respuesta_4b, out int respuesta_int_4b))
                        {
                            worksheet_effective.Cell("AB" + fila_inicio).Value = respuesta_int_4b;
                            worksheet_effective.Cell("AB" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AB" + fila_inicio).Value = "";
                        }
                        string? respuesta_4c = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "4C")?.RespuestaTexto;
                        if (int.TryParse(respuesta_4c, out int respuesta_int_4c))
                        {
                            worksheet_effective.Cell("AC" + fila_inicio).Value = respuesta_int_4c;
                            worksheet_effective.Cell("AC" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AC" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("AD" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "5")?.RespuestaTexto ?? "";
                        worksheet_effective.Cell("AE" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "6")?.RespuestaTexto == "True" ? "1" : "2";
                        worksheet_effective.Cell("AF" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "7")?.RespuestaTexto == "True" ? "1" : "2";
                        worksheet_effective.Cell("AG" + fila_inicio).Value = encuesta.CsGeneral;
                        worksheet_effective.Cell("AG" + fila_inicio).Style.NumberFormat.Format = "0.0%";
                        worksheet_effective.Range($"R{fila_inicio}:AG{fila_inicio}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }
                    else
                    {
                        worksheet_effective.Cell("Q" + fila_inicio).Value = encuesta.IdAtencionNavigation.Descripcion ?? "";
                        worksheet_effective.Cell("R" + fila_inicio).Value = encuesta.IdAtencionNavigation.TipoOt.ToString() ?? "";
                        worksheet_effective.Cell("S" + fila_inicio).Value = encuesta.IdAtencionNavigation.TipoOt1.ToString() ?? "";
                        worksheet_effective.Cell("T" + fila_inicio).Value = encuesta.IdAtencionNavigation.Odometro.ToString() ?? "";
                        worksheet_effective.Cell("U" + fila_inicio).Value = encuesta.IdAtencionNavigation.NumeroOt ?? "";
                        worksheet_effective.Cell("V" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "A")?.RespuestaTexto == "True" ? "1" : "2";
                        string? respuesta_1 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1")?.RespuestaTexto;
                        if (int.TryParse(respuesta_1, out int respuesta_int_1))
                        {
                            worksheet_effective.Cell("W" + fila_inicio).Value = respuesta_int_1;
                            worksheet_effective.Cell("W" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("W" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("X" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1.1")?.RespuestaTexto ?? "";
                        worksheet_effective.Cell("Y" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1.2")?.RespuestaTexto ?? "";
                        worksheet_effective.Cell("Z" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "1.3")?.RespuestaTexto ?? "";
                        string? respuesta_2 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "2")?.RespuestaTexto;
                        if (int.TryParse(respuesta_2, out int respuesta_int_2))
                        {
                            worksheet_effective.Cell("AA" + fila_inicio).Value = respuesta_int_2;
                            worksheet_effective.Cell("AA" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AA" + fila_inicio).Value = "99";
                        }
                        string? respuesta_3 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "3")?.RespuestaTexto;
                        if (int.TryParse(respuesta_3, out int respuesta_int_3))
                        {
                            worksheet_effective.Cell("AB" + fila_inicio).Value = respuesta_int_3;
                            worksheet_effective.Cell("AB" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AB" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("AC" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "3.1")?.RespuestaTexto ?? "";
                        string? respuesta_4 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "4")?.RespuestaTexto;
                        if (int.TryParse(respuesta_4, out int respuesta_int_4))
                        {
                            worksheet_effective.Cell("AD" + fila_inicio).Value = respuesta_int_4;
                            worksheet_effective.Cell("AD" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AD" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("AE" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "4.1")?.RespuestaTexto ?? "";
                        string? respuesta_5 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "5")?.RespuestaTexto;
                        if (int.TryParse(respuesta_5, out int respuesta_int_5))
                        {
                            worksheet_effective.Cell("AF" + fila_inicio).Value = respuesta_int_5;
                            worksheet_effective.Cell("AF" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AF" + fila_inicio).Value = "99";
                        }
                        worksheet_effective.Cell("AG" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "5.1")?.RespuestaTexto ?? "";
                        string? respuesta_6 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "6")?.RespuestaTexto;
                        if (int.TryParse(respuesta_6, out int respuesta_int_6))
                        {
                            worksheet_effective.Cell("AH" + fila_inicio).Value = respuesta_int_6;
                            worksheet_effective.Cell("AH" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AH" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("AI" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "6.1")?.RespuestaTexto ?? "";
                        string? respuesta_7 = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "7")?.RespuestaTexto;
                        if (int.TryParse(respuesta_7, out int respuesta_int_7))
                        {
                            worksheet_effective.Cell("AJ" + fila_inicio).Value = respuesta_int_7;
                            worksheet_effective.Cell("AJ" + fila_inicio).Style.NumberFormat.Format = "0";
                        }
                        else
                        {
                            worksheet_effective.Cell("AJ" + fila_inicio).Value = "";
                        }
                        worksheet_effective.Cell("AK" + fila_inicio).Value = respuestas.FirstOrDefault(r => r.IdPreguntaNavigation.Numero == "8")?.RespuestaTexto == "True" ? "1" : "2";
                        worksheet_effective.Cell("AL" + fila_inicio).Value = encuesta.CsGeneral;
                        worksheet_effective.Cell("AL" + fila_inicio).Style.NumberFormat.Format = "0.0%";
                        worksheet_effective.Range($"V{fila_inicio}:AL{fila_inicio}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }
                    fila_inicio++;
                }
                worksheet_effective.Style.Font.FontSize = 8;
                if(request.IdRol == new Guid("56596CBB-B507-44DB-8C73-1E699533A507") || request.IdRol == new Guid("7D852CAA-6D86-4BAA-A696-A1372910D3EC") || request.IdRol == new Guid("E9191FC3-2E99-44BF-82CF-96A598E6CC21"))
                {
                    fila_inicio = 2;
                    foreach (Encuesta encuesta in encuesta_incidentes)
                    {
                        Region? region = await _empresaRepository.BuscarRegionAsync(encuesta.IdAtencionNavigation.IdLocalidadNavigation?.IdRegion ?? new Guid());
                        worksheet_incidents.Cell("A" + fila_inicio).Value = encuesta.IdAtencion;
                        worksheet_incidents.Cell("B" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdLocalidadNavigation?.Codigo;
                        worksheet_incidents.Cell("C" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdConcesionarioNavigation.Nombre;
                        worksheet_incidents.Cell("D" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdLocalidadNavigation?.Nombre;
                        worksheet_incidents.Cell("E" + fila_inicio).Value = (encuesta.IdAtencionNavigation.IdConcesionarioNavigation.Nombre ?? "") + " " + (encuesta.IdAtencionNavigation.IdLocalidadNavigation?.Nombre ?? "");
                        worksheet_incidents.Cell("F" + fila_inicio).Value = region?.Nombre ?? "";
                        worksheet_incidents.Cell("G" + fila_inicio).Value = encuesta.IdAtencionNavigation.Cliente ?? "";
                        worksheet_incidents.Cell("H" + fila_inicio).Value = encuesta.IdAtencionNavigation.Contacto ?? "";
                        worksheet_incidents.Cell("I" + fila_inicio).Value = encuesta.IdAtencionNavigation.Telefono1 ?? "";
                        worksheet_incidents.Cell("J" + fila_inicio).Value = encuesta.IdAtencionNavigation.Telefono2 ?? "";
                        worksheet_incidents.Cell("K" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdAsesorNavigation.NombreCompleto ?? "";
                        worksheet_incidents.Cell("L" + fila_inicio).Value = encuesta.IdAtencionNavigation.IdAsesorNavigation.Dni ?? "";
                        if (area.Nombre == "Ventas")
                        {
                            worksheet_incidents.Cell("M" + fila_inicio).Value = encuesta.IdAtencionNavigation.FechaEntrega.HasValue ? encuesta.IdAtencionNavigation.FechaEntrega.Value : DateTime.UtcNow;
                        }
                        else if (area.Nombre == "Servicios")
                        {
                            worksheet_incidents.Cell("M" + fila_inicio).Value = encuesta.IdAtencionNavigation.FechaApertura.HasValue ? encuesta.IdAtencionNavigation.FechaApertura.Value : DateTime.UtcNow;
                        }
                        worksheet_incidents.Cell("M" + fila_inicio).Style.NumberFormat.Format = "dd/MM/yyyy";
                        worksheet_incidents.Cell("N" + fila_inicio).Value = encuesta.IdAtencionNavigation.Placa ?? "";
                        worksheet_incidents.Cell("O" + fila_inicio).Value = encuesta.IdAtencionNavigation.Modelo ?? "";
                        worksheet_incidents.Cell("P" + fila_inicio).Value = encuesta.IdAtencionNavigation.AnioFabricacion ?? "";
                        string estadoatencion = "";
                        if (encuesta.IdAtencionNavigation.IdEstadoAtencion.HasValue)
                        {
                            EstadoAtencion? estado = await _empresaRepository.BuscarEstadoAtencionAsync(encuesta.IdAtencionNavigation.IdEstadoAtencion.Value);
                            estadoatencion = estado?.Nombre ?? "";
                        }
                        if (area.Nombre == "Ventas")
                        {
                            worksheet_incidents.Cell("Q" + fila_inicio).Value = encuesta.IdAtencionNavigation.Serie ?? "";
                            worksheet_incidents.Cell("R" + fila_inicio).Value = estadoatencion;
                        }
                        else
                        {
                            worksheet_incidents.Cell("Q" + fila_inicio).Value = encuesta.IdAtencionNavigation.Descripcion ?? "";
                            worksheet_incidents.Cell("R" + fila_inicio).Value = encuesta.IdAtencionNavigation.TipoOt.ToString() ?? "";
                            worksheet_incidents.Cell("S" + fila_inicio).Value = encuesta.IdAtencionNavigation.TipoOt1.ToString() ?? "";
                            worksheet_incidents.Cell("T" + fila_inicio).Value = encuesta.IdAtencionNavigation.Odometro.ToString() ?? "";
                            worksheet_incidents.Cell("U" + fila_inicio).Value = encuesta.IdAtencionNavigation.NumeroOt ?? "";
                            worksheet_incidents.Cell("V" + fila_inicio).Value = estadoatencion;
                        }
                        fila_inicio++;
                    }
                    worksheet_incidents.Style.Font.FontSize = 8;
                }
                else
                {
                    workbook.Worksheets
                        .Where(ws => ws.Name == "Incidencias")
                        .ToList()
                        .ForEach(ws => ws.Delete());
                }
                using var memoryStream = new MemoryStream();
                workbook.SaveAs(memoryStream);
                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<byte[]> DescargarReporteExcelAsesorAsync(KpiAsesorRequest request)
        {
            string? assemblyName = _assembly.GetName().Name;
            if (assemblyName == null)
            {
                throw new Exception("Proyecto no encontrado");
            }
            XLWorkbook workbook = new XLWorkbook();
            Stream? templateStream = null;
            List<PeriodoResponse> periods = request.Periodos
                .Select(p => new PeriodoResponse()
                {
                    Anio = p.Anio,
                    Meses = p.Meses
                })
                .ToList();
            TimeZoneInfo peruTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
            string datetime_ = TimeZoneInfo
                .ConvertTimeFromUtc(DateTime.UtcNow, peruTimeZone)
                .ToString("dd/MM/yyyy HH:mm:ss");
            string periodlabel = "";
            string yearlabel = "";
            foreach (PeriodoResponse period in periods)
            {
                if (yearlabel == period.Anio.ToString())
                {
                    periodlabel += " - ";
                }
                periodlabel += $"{period.Etiqueta}";
                yearlabel = period.Anio.ToString();
            }
            if (periods[0].Meses?.Count < 12)
            {
                periodlabel += $" del {periods[0].Anio}";
            }
            if (!request.IdLocalidad.HasValue)
            {
                Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
                if (area == null)
                {
                    throw new Exception("Area no encontrada");
                }
                string templateFileName = "Plantilla_Reporte_Concesionarios_2026.xlsx";
                string resourcePath = $"{assemblyName}.Templates.{templateFileName}";
                templateStream = _assembly.GetManifestResourceStream(resourcePath);
                if (templateStream == null)
                {
                    throw new FileNotFoundException($"Plantilla '{resourcePath}' no encontrada. ");
                }
                workbook = new XLWorkbook(templateStream);
                IXLWorksheet worksheet = workbook.Worksheet(area.Nombre.ToUpper());
                string currentWorksheetName = worksheet.Name;
                workbook.Worksheets
                    .Where(ws => ws.Name != currentWorksheetName)
                    .ToList()
                    .ForEach(ws => ws.Delete());
                ListLocalidadRequest concesionario_request = new ListLocalidadRequest()
                {
                    IdArea = request.IdArea,
                    IdMarca = request.IdMarca,
                    IdEstudio = request.IdEstudio,
                    IdConcesionario = request.IdConcesionario
                };
                IEnumerable<Localidad> locales = await _empresaRepository.ListarLocalidadesAsync(concesionario_request);
                locales = locales.OrderBy(c => c.Nombre).OrderBy(c => c.IdRegionNavigation.Nombre);
                IEnumerable<KpiReporteConcesionario> kpi_reportes = await _kpiRepository.ListarKpisReporteConcesionarioAsync(request);
                kpi_reportes = kpi_reportes
                    .OrderBy(kpi => kpi.IdConcesionarioNavigation?.Nombre)
                    .OrderBy(kpi => kpi.IdRegionNavigation?.Nombre);
                int rowstart = 4;
                string[] colors = ["#E2EFDA", "#FCE4D6", "#CCCCFF", "#D9D9D9"];
                foreach (Localidad local in locales)
                {
                    List<KpiReporteConcesionario> filas = kpi_reportes.Where(k => k.IdLocalidad == local.Id).ToList();
                    KpiReporteConcesionario fila = new KpiReporteConcesionario()
                    {
                        Cantidad = filas.Sum(f => f.Cantidad),
                        CsAsesorCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas.Sum(f => f.Cantidad)),
                        CsEntregaCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas.Sum(f => f.Cantidad)),
                        CsCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsCalculado)) / (filas.Sum(f => f.Cantidad))
                    };
                    string color = "";
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "CENTRO") color = colors[0];
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "LIMA") color = colors[1];
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "NORTE") color = colors[2];
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "SUR") color = colors[3];
                    if (area.Nombre == "Ventas")
                    {
                        worksheet.Cell("P" + 1).Value = datetime_;
                        worksheet.Cell("P" + 2).Value = periodlabel;
                        worksheet.Cell("A" + rowstart).Value = local.Codigo;
                        worksheet.Cell("B" + rowstart).Value = local.IdConcesionarioNavigation.Nombre;
                        worksheet.Cell("C" + rowstart).Value = local.Nombre;
                        worksheet.Cell("D" + rowstart).Value = local.IdRegionNavigation?.Nombre?.ToUpper();
                        worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(color);
                        worksheet.Cell("E" + rowstart).Value = fila == null ? 0 : fila.Cantidad;
                        if(fila == null || fila.Cantidad == 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                            worksheet.Cell("H" + rowstart).Value = "N.D.";
                            worksheet.Cell("I" + rowstart).Value = "N.D.";
                            worksheet.Cell("J" + rowstart).Value = "N.D.";
                            worksheet.Cell("K" + rowstart).Value = "N.D.";
                            worksheet.Cell("L" + rowstart).Value = "N.D.";
                            worksheet.Cell("M" + rowstart).Value = "N.D.";
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorConcesionario> indicadores = await _kpiRepository.ListarKpisReporteIndicadorConcesionarioAsync(filas.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorConcesionario> indicatorsAmab = indicadores.Where(i => i.IdIndicador == 1).ToList();
                            KpiReporteIndicadorConcesionario indicatorAmab = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsAmab.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsAmab.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsAmab.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsTec = indicadores.Where(i => i.IdIndicador == 2).ToList();
                            KpiReporteIndicadorConcesionario indicatorTec = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsTec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsTec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsTec.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsCom = indicadores.Where(i => i.IdIndicador == 3).ToList();
                            KpiReporteIndicadorConcesionario indicatorCom = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsCom.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsCom.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsCom.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsDate = indicadores.Where(i => i.IdIndicador == 4).ToList();
                            KpiReporteIndicadorConcesionario? indicatorDate = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsDate.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsDate.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsDate.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsCond = indicadores.Where(i => i.IdIndicador == 5).ToList();
                            KpiReporteIndicadorConcesionario? indicatorCond = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsCond.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsCond.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsCond.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsInfo = indicadores.Where(i => i.IdIndicador == 6).ToList();
                            KpiReporteIndicadorConcesionario? indicatorInfo = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsInfo.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsInfo.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsInfo.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatorAmab == null ? 0 : indicatorAmab.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatorTec == null ? 0 : indicatorTec.CsCalculated;
                            worksheet.Cell("H" + rowstart).Value = indicatorCom == null ? 0 : indicatorCom.CsCalculated;
                            worksheet.Cell("I" + rowstart).Value = fila.CsAsesorCalculado;
                            worksheet.Cell("J" + rowstart).Value = indicatorDate == null ? 0 : indicatorDate.CsCalculated;
                            worksheet.Cell("K" + rowstart).Value = indicatorCond == null ? 0 : indicatorCond.CsCalculated;
                            worksheet.Cell("L" + rowstart).Value = indicatorInfo == null ? 0 : indicatorInfo.CsCalculated;
                            worksheet.Cell("M" + rowstart).Value = fila.CsEntregaCalculado; ;
                            worksheet.Range($"F{rowstart}:M{rowstart}").Style.NumberFormat.Format = "0.0%";
                        }
                        worksheet.Cell("I" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                        worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                        worksheet.Range($"A{rowstart}:M{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Range($"A{rowstart}:M{rowstart}").Style.Font.FontSize = 10;
                    }
                    else
                    {
                        worksheet.Cell("J" + 1).Value = datetime_;
                        worksheet.Cell("J" + 2).Value = periodlabel;
                        worksheet.Cell("A" + rowstart).Value = local.Codigo;
                        worksheet.Cell("B" + rowstart).Value = local.IdConcesionarioNavigation.Nombre;
                        worksheet.Cell("C" + rowstart).Value = local.Nombre;
                        worksheet.Cell("D" + rowstart).Value = local.IdRegionNavigation?.Nombre?.ToUpper();
                        worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(color);
                        worksheet.Cell("E" + rowstart).Value = fila == null ? 0 : fila.Cantidad;
                        if (fila == null || fila.Cantidad == 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorConcesionario> indicadores = await _kpiRepository.ListarKpisReporteIndicadorConcesionarioAsync(filas.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorConcesionario> indicatorsAdv = indicadores.Where(i => i.IdIndicador == 8).ToList();
                            KpiReporteIndicadorConcesionario indicatorAdv = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsAdv.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsAdv.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsAdv.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatorAdv == null ? 0 : indicatorAdv.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatorAdv == null ? 0 : indicatorAdv.CsCalculated;
                            worksheet.Range($"F{rowstart}:G{rowstart}").Style.NumberFormat.Format = "0.0%";
                        }
                        worksheet.Cell("F" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#C6E0B4");
                        worksheet.Cell("G" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFE699");
                        worksheet.Range($"A{rowstart}:G{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Range($"A{rowstart}:G{rowstart}").Style.Font.FontSize = 10;
                    }
                    rowstart++;
                }
                if (!request.IdConcesionario.HasValue)
                {
                    rowstart++;
                    IEnumerable<KpiReporteConcesionario> kpi_regiones = await _kpiRepository.ListarKpisReporteConcesionarioRegionAsync(request);
                    kpi_regiones = kpi_regiones
                        .OrderBy(kpi => kpi.IdRegionNavigation.Nombre);
                    IEnumerable<Region> regiones = await _empresaRepository.ListarRegionesAsync();
                    regiones = regiones
                        .OrderBy(r => r.Nombre);
                    string[] regionColors = [colors[0], colors[1], colors[2], colors[3]];
                    if (area.Nombre == "Ventas")
                    {
                        worksheet.Cell("D" + rowstart).Value = "Regiòn";
                        worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("D" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("E" + rowstart).Value = "Muestra";
                        worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#595959");
                        worksheet.Cell("E" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("F" + rowstart).Value = "AMABILIDAD CORTESÍA";
                        worksheet.Cell("F" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("G" + rowstart).Value = "EXPLICACIÓN TÉCNICA";
                        worksheet.Cell("G" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("H" + rowstart).Value = "COMUNICACIÓN PROCESO ENTREGA";
                        worksheet.Cell("H" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("I" + rowstart).Value = "SSI ASESOR";
                        worksheet.Cell("I" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                        worksheet.Cell("J" + rowstart).Value = "CUMPLIMIENTO FECHA Y HORA";
                        worksheet.Cell("J" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("K" + rowstart).Value = "CONDICIONES ACORDADAS";
                        worksheet.Cell("K" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("L" + rowstart).Value = "INFORMACIÓN DE GARANTÍA";
                        worksheet.Cell("L" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("M" + rowstart).Value = "SSI ENTREGA";
                        worksheet.Cell("M" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                        worksheet.Range($"D{rowstart}:M{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        rowstart++;
                        int indice_color = 0;
                        foreach (Region region in regiones)
                        {
                            if (region.Id == new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))
                            {
                                continue;
                            }
                            List<KpiReporteConcesionario> filas = kpi_regiones.Where(k => k.IdRegion == region.Id).ToList();
                            KpiReporteConcesionario fila = new KpiReporteConcesionario()
                            {
                                Cantidad = filas.Sum(f => f.Cantidad),
                                CsAsesorCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsEntregaCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsCalculado)) / (filas.Sum(f => f.Cantidad))
                            };
                            string regioncolor = colors[indice_color];
                            worksheet.Cell("D" + rowstart).Value = region.Nombre ?? "";
                            worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(regioncolor);
                            worksheet.Cell("E" + rowstart).Value = fila.Cantidad;
                            worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(regioncolor);
                            if (fila.Cantidad == 0)
                            {
                                worksheet.Cell("F" + rowstart).Value = "N.D.";
                                worksheet.Cell("G" + rowstart).Value = "N.D.";
                                worksheet.Cell("H" + rowstart).Value = "N.D.";
                                worksheet.Cell("I" + rowstart).Value = "N.D.";
                                worksheet.Cell("J" + rowstart).Value = "N.D.";
                                worksheet.Cell("K" + rowstart).Value = "N.D.";
                                worksheet.Cell("L" + rowstart).Value = "N.D.";
                                worksheet.Cell("M" + rowstart).Value = "N.D.";
                            }
                            else
                            {
                                IEnumerable<KpiReporteIndicadorConcesionario> indicadores = await _kpiRepository.ListarKpisReporteIndicadorConcesionarioAsync(filas.Select(f => f.Id).ToList());
                                List<KpiReporteIndicadorConcesionario> indicatorsAmab = indicadores.Where(i => i.IdIndicador == 1).ToList();
                                KpiReporteIndicadorConcesionario indicatorAmab = new KpiReporteIndicadorConcesionario()
                                {
                                    CsCalculated = indicatorsAmab.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsAmab.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsAmab.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorConcesionario> indicatorsTec = indicadores.Where(i => i.IdIndicador == 2).ToList();
                                KpiReporteIndicadorConcesionario indicatorTec = new KpiReporteIndicadorConcesionario()
                                {
                                    CsCalculated = indicatorsTec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsTec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsTec.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorConcesionario> indicatorsCom = indicadores.Where(i => i.IdIndicador == 3).ToList();
                                KpiReporteIndicadorConcesionario indicatorCom = new KpiReporteIndicadorConcesionario()
                                {
                                    CsCalculated = indicatorsCom.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsCom.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsCom.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorConcesionario> indicatorsDate = indicadores.Where(i => i.IdIndicador == 4).ToList();
                                KpiReporteIndicadorConcesionario? indicatorDate = new KpiReporteIndicadorConcesionario()
                                {
                                    CsCalculated = indicatorsDate.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsDate.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsDate.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorConcesionario> indicatorsCond = indicadores.Where(i => i.IdIndicador == 5).ToList();
                                KpiReporteIndicadorConcesionario? indicatorCond = new KpiReporteIndicadorConcesionario()
                                {
                                    CsCalculated = indicatorsCond.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsCond.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsCond.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorConcesionario> indicatorsInfo = indicadores.Where(i => i.IdIndicador == 6).ToList();
                                KpiReporteIndicadorConcesionario? indicatorInfo = new KpiReporteIndicadorConcesionario()
                                {
                                    CsCalculated = indicatorsInfo.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsInfo.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsInfo.Sum(i => i.Cantidad ?? 0))
                                };
                                worksheet.Cell("F" + rowstart).Value = indicatorAmab == null ? 0 : indicatorAmab.CsCalculated;
                                worksheet.Cell("G" + rowstart).Value = indicatorTec == null ? 0 : indicatorTec.CsCalculated;
                                worksheet.Cell("H" + rowstart).Value = indicatorCom == null ? 0 : indicatorCom.CsCalculated;
                                worksheet.Cell("I" + rowstart).Value = fila.CsAsesorCalculado;
                                worksheet.Cell("J" + rowstart).Value = indicatorDate == null ? 0 : indicatorDate.CsCalculated;
                                worksheet.Cell("K" + rowstart).Value = indicatorCond == null ? 0 : indicatorCond.CsCalculated;
                                worksheet.Cell("L" + rowstart).Value = indicatorInfo == null ? 0 : indicatorInfo.CsCalculated;
                                worksheet.Cell("M" + rowstart).Value = fila.CsEntregaCalculado;
                                worksheet.Range($"F{rowstart}:M{rowstart}").Style.NumberFormat.Format = "0.0%";
                            }
                            worksheet.Range($"D{rowstart}:M{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            worksheet.Range($"D{rowstart}:M{rowstart}").Style.Font.FontSize = 10;
                            rowstart++;
                            indice_color++;
                        }
                        List<KpiReporteConcesionario> filas_nacional = kpi_regiones.Where(kpi => kpi.IdRegion.Equals(new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))).ToList();
                        KpiReporteConcesionario fila_nacional = new KpiReporteConcesionario()
                        {
                            Cantidad = filas_nacional.Sum(f => f.Cantidad),
                            CsAsesorCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsEntregaCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsCalculado)) / (filas_nacional.Sum(f => f.Cantidad))
                        };
                        worksheet.Cell("D" + rowstart).Value = "NACIONAL";
                        worksheet.Cell("E" + rowstart).Value = fila_nacional == null ? 0 : fila_nacional.Cantidad;
                        if (fila_nacional == null || fila_nacional.Cantidad <= 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                            worksheet.Cell("H" + rowstart).Value = "N.D.";
                            worksheet.Cell("I" + rowstart).Value = "N.D.";
                            worksheet.Cell("J" + rowstart).Value = "N.D.";
                            worksheet.Cell("K" + rowstart).Value = "N.D.";
                            worksheet.Cell("L" + rowstart).Value = "N.D.";
                            worksheet.Cell("M" + rowstart).Value = "N.D.";
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorConcesionario> indicadores = await _kpiRepository.ListarKpisReporteIndicadorConcesionarioAsync(filas_nacional.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorConcesionario> indicatorsAmab = indicadores.Where(i => i.IdIndicador == 1).ToList();
                            KpiReporteIndicadorConcesionario indicatorAmab = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsAmab.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsAmab.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsAmab.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsTec = indicadores.Where(i => i.IdIndicador == 2).ToList();
                            KpiReporteIndicadorConcesionario indicatorTec = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsTec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsTec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsTec.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsCom = indicadores.Where(i => i.IdIndicador == 3).ToList();
                            KpiReporteIndicadorConcesionario indicatorCom = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsCom.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsCom.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsCom.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsDate = indicadores.Where(i => i.IdIndicador == 4).ToList();
                            KpiReporteIndicadorConcesionario? indicatorDate = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsDate.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsDate.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsDate.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsCond = indicadores.Where(i => i.IdIndicador == 5).ToList();
                            KpiReporteIndicadorConcesionario? indicatorCond = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsCond.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsCond.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsCond.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorConcesionario> indicatorsInfo = indicadores.Where(i => i.IdIndicador == 6).ToList();
                            KpiReporteIndicadorConcesionario? indicatorInfo = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsInfo.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsInfo.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsInfo.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatorAmab == null ? 0 : indicatorAmab.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatorTec == null ? 0 : indicatorTec.CsCalculated;
                            worksheet.Cell("H" + rowstart).Value = indicatorCom == null ? 0 : indicatorCom.CsCalculated;
                            worksheet.Cell("I" + rowstart).Value = fila_nacional.CsAsesorCalculado;
                            worksheet.Cell("J" + rowstart).Value = indicatorDate == null ? 0 : indicatorDate.CsCalculated;
                            worksheet.Cell("K" + rowstart).Value = indicatorCond == null ? 0 : indicatorCond.CsCalculated;
                            worksheet.Cell("L" + rowstart).Value = indicatorInfo == null ? 0 : indicatorInfo.CsCalculated;
                            worksheet.Cell("M" + rowstart).Value = fila_nacional.CsEntregaCalculado;
                            worksheet.Range($"F{rowstart}:M{rowstart}").Style.NumberFormat.Format = "0.0%";
                        }
                        worksheet.Range($"D{rowstart}:M{rowstart}").Style.Fill.BackgroundColor = XLColor.FromHtml("#9BC2E6");
                        worksheet.Range($"D{rowstart}:M{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Range($"D{rowstart}:M{rowstart}").Style.Font.FontSize = 10;
                    }
                    else
                    {
                        worksheet.Cell("D" + rowstart).Value = "Regiòn";
                        worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("D" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("E" + rowstart).Value = "Muestra";
                        worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#595959");
                        worksheet.Cell("E" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("F" + rowstart).Value = "Asesor de Servicios";
                        worksheet.Cell("F" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("G" + rowstart).Value = "CSI ASESOR";
                        worksheet.Cell("G" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                        worksheet.Range($"D{rowstart}:G{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        rowstart++;
                        int indice_color = 0;
                        foreach (Region region in regiones)
                        {
                            if (region.Id == new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))
                            {
                                continue;
                            }
                            List<KpiReporteConcesionario> filas = kpi_regiones.Where(f => f.IdRegion == region.Id).ToList();
                            KpiReporteConcesionario fila = new KpiReporteConcesionario()
                            {
                                Cantidad = filas.Sum(f => f.Cantidad),
                                CsAsesorCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsEntregaCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsCalculado)) / (filas.Sum(f => f.Cantidad))
                            };
                            string regioncolor = colors[indice_color];
                            worksheet.Cell("D" + rowstart).Value = region.Nombre ?? "";
                            worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(regioncolor);
                            worksheet.Cell("E" + rowstart).Value = fila.Cantidad;
                            if (fila.Cantidad == 0)
                            {
                                worksheet.Cell("F" + rowstart).Value = "N.D.";
                                worksheet.Cell("G" + rowstart).Value = "N.D.";
                            }
                            else
                            {
                                IEnumerable<KpiReporteIndicadorConcesionario> indicadores = await _kpiRepository.ListarKpisReporteIndicadorConcesionarioAsync(filas.Select(f => f.Id).ToList());
                                List<KpiReporteIndicadorConcesionario> indicatorsAdv = indicadores.Where(i => i.IdIndicador == 8).ToList();
                                KpiReporteIndicadorConcesionario indicatorAdv = new KpiReporteIndicadorConcesionario()
                                {
                                    CsCalculated = indicatorsAdv.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsAdv.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsAdv.Sum(i => i.Cantidad ?? 0))
                                };
                                worksheet.Cell("F" + rowstart).Value = indicatorAdv == null ? 0 : indicatorAdv.CsCalculated;
                                worksheet.Cell("G" + rowstart).Value = indicatorAdv == null ? 0 : indicatorAdv.CsCalculated;
                                worksheet.Range($"F{rowstart}:G{rowstart}").Style.NumberFormat.Format = "0.0%";
                            }
                            worksheet.Cell("G" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFE699");
                            worksheet.Range($"D{rowstart}:G{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            rowstart++;
                            indice_color++;
                        }
                        List<KpiReporteConcesionario> filas_nacional = kpi_regiones.Where(kpi => kpi.IdRegion.Equals(new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))).ToList();
                        KpiReporteConcesionario fila_nacional = new KpiReporteConcesionario()
                        {
                            Cantidad = filas_nacional.Sum(f => f.Cantidad),
                            CsAsesorCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsEntregaCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsCalculado)) / (filas_nacional.Sum(f => f.Cantidad))
                        };
                        worksheet.Cell("D" + rowstart).Value = "NACIONAL";
                        worksheet.Cell("E" + rowstart).Value = fila_nacional == null ? 0 : fila_nacional.Cantidad;
                        if (fila_nacional == null || fila_nacional.Cantidad <= 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorConcesionario> indicadores = await _kpiRepository.ListarKpisReporteIndicadorConcesionarioAsync(filas_nacional.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorConcesionario> indicatorsAdv = indicadores.Where(i => i.IdIndicador == 8).ToList();
                            KpiReporteIndicadorConcesionario indicatorAdv = new KpiReporteIndicadorConcesionario()
                            {
                                CsCalculated = indicatorsAdv.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsAdv.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsAdv.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatorAdv == null ? 0 : indicatorAdv.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatorAdv == null ? 0 : indicatorAdv.CsCalculated;
                            worksheet.Range($"F{rowstart}:G{rowstart}").Style.NumberFormat.Format = "0.0%";
                        }
                        worksheet.Range($"D{rowstart}:G{rowstart}").Style.Fill.BackgroundColor = XLColor.FromHtml("#9BC2E6");
                        worksheet.Range($"D{rowstart}:G{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }
                }
            }
            else
            {
                Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
                if (area == null)
                {
                    throw new Exception("Area no encontrada");
                }
                string templateFileName = $"Plantilla_Reporte_Asesores_2026.xlsx";
                Localidad? localidad = await _empresaRepository.BuscarLocalAsync(request.IdLocalidad.Value);
                if (localidad == null)
                {
                    throw new Exception("Local no encontrado");
                }
                Concesionario? concesionario = await _empresaRepository.BuscarConcesionarioAsync(localidad.IdConcesionario);
                if(concesionario == null)
                {
                    throw new Exception("Concesionario no encontrado");
                }
                string resourcePath = $"{assemblyName}.Templates.{templateFileName}";
                templateStream = _assembly.GetManifestResourceStream(resourcePath);
                if (templateStream == null)
                {
                    throw new FileNotFoundException($"Plantilla '{resourcePath}' no encontrada. ");
                }
                workbook = new XLWorkbook(templateStream);
                IXLWorksheet worksheet = workbook.Worksheet($"Asesores_{area.Nombre}");
                string currentWorksheetName = worksheet.Name;
                workbook.Worksheets
                    .Where(ws => ws.Name != currentWorksheetName)
                    .ToList()
                    .ForEach(ws => ws.Delete());
                int rowstart = 4;
                List<Asesor> asesoreslista = new List<Asesor>();
                if (!request.IdAsesor.HasValue)
                {
                    IEnumerable<Asesor> asesores = await _asesorRepository.ListarAsync(new ListAsesorRequest()
                    {
                        IdArea = request.IdArea,
                        IdConcesionario = request.IdConcesionario,
                        IdLocalidad = request.IdLocalidad
                    });
                    asesores = asesores
                        .OrderBy(a => a.NombreCompleto);
                    asesoreslista = asesores.ToList();
                }
                else
                {
                    Asesor? asesor = await _asesorRepository.BuscarAsync(request.IdAsesor.Value);
                    if(asesor == null)
                    {
                        throw new Exception("Asesor no encontrado");
                    }
                    asesoreslista = [asesor];
                }
                if (asesoreslista.Any())
                {
                    var mergedRange = worksheet.Range($"A{rowstart}:A{rowstart + asesoreslista.Count() - 1}");
                    mergedRange.Merge();
                    mergedRange.Cell(1, 1).Value = $"{concesionario.Nombre} {localidad.Nombre}" ?? "";
                    mergedRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    foreach (Asesor asesor in asesoreslista)
                    {
                        IEnumerable<KpiReporteAsesor> filas = await _kpiRepository.ListarKpisReporteAsesorAsync(new KpiAsesorRequest()
                        {
                            IdMarca = request.IdMarca,
                            IdEstudio = request.IdEstudio,
                            IdArea = request.IdArea,
                            IdConcesionario = request.IdConcesionario,
                            IdLocalidad = request.IdLocalidad,
                            Periodos = request.Periodos,
                            IdAsesor = asesor.Id
                        });
                        KpiReporteAsesor fila = new KpiReporteAsesor()
                        {
                            Cantidad = filas.Sum(k => k.Cantidad),
                            CsCalculado = filas.Sum(k => k.Cantidad) <= 0 ? 0 : (filas.Sum(k => k.Cantidad * k.CsCalculado) / filas.Sum(k => k.Cantidad))
                        };
                        worksheet.Cell("B" + rowstart).Value = asesor.NombreCompleto ?? "";
                        worksheet.Cell("C" + rowstart).Value = fila.Cantidad;
                        worksheet.Cell("C" + rowstart).Style.NumberFormat.Format = "0";
                        if (area.Nombre == "Ventas")
                        {
                            worksheet.Cell("J" + 1).Value = datetime_;
                            worksheet.Cell("J" + 2).Value = periodlabel;
                            if (fila.Cantidad == 0)
                            {
                                worksheet.Cell("D" + rowstart).Value = "N.D.";
                                worksheet.Cell("E" + rowstart).Value = "N.D.";
                                worksheet.Cell("F" + rowstart).Value = "N.D.";
                                worksheet.Cell("G" + rowstart).Value = "N.D.";
                            }
                            else
                            {
                                IEnumerable<KpiReporteIndicadorAsesor> indicadores = await _kpiRepository.ListarKpisReporteIndicadorAsesorAsync(filas.Select(f => f.Id).ToList());
                                List<KpiReporteIndicadorAsesor> indicadoresAmb = indicadores.Where(i => i.IdIndicador == 1).ToList();
                                KpiReporteIndicadorAsesor indicadorAmb = new KpiReporteIndicadorAsesor()
                                {
                                    CsCalculado = indicadoresAmb.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicadoresAmb.Sum(i => i.Cantidad * i.CsCalculado ?? 0)) / (indicadoresAmb.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorAsesor> indicadoresTec = indicadores.Where(i => i.IdIndicador == 2).ToList();
                                KpiReporteIndicadorAsesor indicadorTec = new KpiReporteIndicadorAsesor()
                                {
                                    CsCalculado = indicadoresTec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicadoresTec.Sum(i => i.Cantidad * i.CsCalculado ?? 0)) / (indicadoresTec.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorAsesor> indicadoresEnt = indicadores.Where(i => i.IdIndicador == 3).ToList();
                                KpiReporteIndicadorAsesor indicadorEnt = new KpiReporteIndicadorAsesor()
                                {
                                    CsCalculado = indicadoresEnt.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicadoresEnt.Sum(i => i.Cantidad * i.CsCalculado ?? 0)) / (indicadoresEnt.Sum(i => i.Cantidad ?? 0))
                                };
                                worksheet.Cell("D" + rowstart).Value = indicadorAmb == null ? 0 : indicadorAmb.CsCalculado;
                                worksheet.Cell("E" + rowstart).Value = indicadorTec == null ? 0 : indicadorTec.CsCalculado;
                                worksheet.Cell("F" + rowstart).Value = indicadorEnt == null ? 0 : indicadorEnt.CsCalculado;
                                worksheet.Cell("G" + rowstart).Value = fila.CsCalculado;
                                worksheet.Range($"D{rowstart}:G{rowstart}").Style.NumberFormat.Format = "0.0%";
                            }
                            worksheet.Cell("G" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                            worksheet.Range($"A{rowstart}:G{rowstart}").Style.Font.FontSize = 10;
                        }
                        else
                        {
                            worksheet.Cell("H" + 1).Value = datetime_;
                            worksheet.Cell("H" + 2).Value = periodlabel;
                            if (fila.Cantidad == 0)
                            {
                                worksheet.Cell("D" + rowstart).Value = "N.D.";
                                worksheet.Cell("E" + rowstart).Value = "N.D.";
                            }
                            else
                            {
                                IEnumerable<KpiReporteIndicadorAsesor> indicadores = await _kpiRepository.ListarKpisReporteIndicadorAsesorAsync(filas.Select(f => f.Id).ToList());
                                List<KpiReporteIndicadorAsesor> indicadoresAse = indicadores.Where(i => i.IdIndicador == 8).ToList();
                                KpiReporteIndicadorAsesor indicadorAse = new KpiReporteIndicadorAsesor()
                                {
                                    CsCalculado = indicadoresAse.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicadoresAse.Sum(i => i.Cantidad * i.CsCalculado ?? 0)) / (indicadoresAse.Sum(i => i.Cantidad ?? 0))
                                };
                                worksheet.Cell("D" + rowstart).Value = indicadorAse == null ? 0 : indicadorAse.CsCalculado;
                                worksheet.Cell("E" + rowstart).Value = fila.CsCalculado;
                                worksheet.Range($"D{rowstart}:E{rowstart}").Style.NumberFormat.Format = "0.0%";
                            }
                            worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#C6E0B4");
                            worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFE699");
                            worksheet.Range($"A{rowstart}:E{rowstart}").Style.Font.FontSize = 10;
                        }
                        rowstart++;
                    }
                }
            }
            using var memoryStream = new MemoryStream();
            workbook.SaveAs(memoryStream);
            return memoryStream.ToArray();
        }

        public async Task<byte[]> DescargarReporteExcelConcesionarioAsync(KpiConcesionarioRequest request)
        {
            try
            {
                string? assemblyName = _assembly.GetName().Name;
                if (assemblyName == null)
                {
                    throw new Exception("Proyecto no encontrado");
                }
                List<PeriodoResponse> periods = request.Periodos
                    .Select(p => new PeriodoResponse()
                    {
                        Anio = p.Anio,
                        Meses = p.Meses
                    })
                    .ToList();
                TimeZoneInfo peruTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                string datetime_ = TimeZoneInfo
                    .ConvertTimeFromUtc(DateTime.UtcNow, peruTimeZone)
                    .ToString("dd/MM/yyyy HH:mm:ss");
                string periodlabel = "";
                string yearlabel = "";
                foreach (PeriodoResponse period in periods)
                {
                    if (yearlabel == period.Anio.ToString())
                    {
                        periodlabel += " - ";
                    }
                    periodlabel += $"{period.Etiqueta}";
                    yearlabel = period.Anio.ToString();
                }
                if (periods[0].Meses?.Count < 12)
                {
                    periodlabel += $" del {periods[0].Anio}";
                }
                Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
                if (area == null)
                {
                    throw new Exception("Area no encontrada");
                }
                string[] colors = ["#E2EFDA", "#FCE4D6", "#CCCCFF", "#D9D9D9"];
                string templateFileName = "Plantilla_Reporte_KPI.xlsx";
                string resourcePath = $"{assemblyName}.Templates.{templateFileName}";
                using Stream? stream = _assembly.GetManifestResourceStream(resourcePath);
                if (stream == null)
                {
                    throw new FileNotFoundException($"Plantilla '{resourcePath}' no encontrada. ");
                }
                XLWorkbook workbook = new XLWorkbook(stream);
                IXLWorksheet worksheet = workbook.Worksheet(area.Nombre);
                string currentWorksheetName = worksheet.Name;
                workbook.Worksheets
                    .Where(ws => ws.Name != currentWorksheetName)
                    .ToList()
                    .ForEach(ws => ws.Delete());
                ListLocalidadRequest local_request = new ListLocalidadRequest()
                {
                    IdArea = request.IdArea,
                    IdMarca = request.IdMarca,
                    IdEstudio = request.IdEstudio,
                    IdConcesionario = request.IdConcesionario
                };
                List<Localidad> localeslista = new List<Localidad>();
                if (!request.IdLocalidad.HasValue)
                {
                    IEnumerable<Localidad> locales = await _empresaRepository.ListarLocalidadesAsync(local_request);
                    locales = locales.OrderBy(c => c.Nombre).OrderBy(c => c.IdRegionNavigation.Nombre);
                    localeslista = locales.ToList();
                }
                else
                {
                    Localidad? local = await _empresaRepository.BuscarLocalAsync(request.IdLocalidad.Value);
                    if (local == null)
                    {
                        throw new Exception("No existe el concesionario.");
                    }
                    localeslista = [local];
                }
                IEnumerable<KpiReporteGeneral> kpi_reportes = await _kpiRepository.ListarKpisReporteGeneralAsync(request);
                kpi_reportes = kpi_reportes
                    .OrderBy(kpi => kpi.IdConcesionarioNavigation?.Nombre);
                int rowstart = 4;
                foreach (Localidad local in localeslista)
                {
                    List<KpiReporteGeneral> filas = kpi_reportes.Where(k => k.IdLocalidad == local.Id).ToList();
                    KpiReporteGeneral fila = new KpiReporteGeneral()
                    {
                        Cantidad = filas.Sum(f => f.Cantidad),
                        CsAsesorCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas.Sum(f => f.Cantidad)),
                        CsEntregaCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas.Sum(f => f.Cantidad)),
                        CsCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsCalculado)) / (filas.Sum(f => f.Cantidad)),
                        CantidadPromotor = filas.Sum(f => f.CantidadPromotor),
                        CantidadNeutral = filas.Sum(f => f.CantidadNeutral),
                        CantidadDetractor = filas.Sum(f => f.CantidadDetractor)
                    };
                    decimal npscalculado = fila.CantidadPromotor - fila.CantidadDetractor < 0 || fila.Cantidad <= 0 ? 0 : (decimal)((fila.CantidadPromotor - fila.CantidadDetractor) ?? 0) / ((fila.CantidadPromotor + fila.CantidadNeutral + fila.CantidadDetractor) ?? 1);
                    string color = "";
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "CENTRO") color = colors[0];
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "LIMA") color = colors[1];
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "NORTE") color = colors[2];
                    if (local.IdRegionNavigation?.Nombre?.ToUpper() == "SUR") color = colors[3];
                    worksheet.Cell("A" + rowstart).Value = local.Codigo ?? "";
                    worksheet.Cell("B" + rowstart).Value = local.IdConcesionarioNavigation.Nombre ?? "";
                    worksheet.Cell("C" + rowstart).Value = local.Nombre ?? "";
                    worksheet.Cell("D" + rowstart).Value = local.IdRegionNavigation?.Nombre ?? "";
                    worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(color);
                    worksheet.Cell("E" + rowstart).Value = fila == null ? 0 : fila.Cantidad;
                    worksheet.Cell("E" + rowstart).Style.NumberFormat.Format = "0";
                    if (area.Nombre == "Ventas")
                    {
                        worksheet.Cell("R" + 1).Value = datetime_;
                        worksheet.Cell("R" + 2).Value = periodlabel;
                        if (fila == null || fila.Cantidad == 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                            worksheet.Cell("H" + rowstart).Value = "N.D.";
                            worksheet.Cell("I" + rowstart).Value = "N.D.";
                            worksheet.Cell("I" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2EFDA");
                            worksheet.Cell("J" + rowstart).Value = "N.D.";
                            worksheet.Cell("K" + rowstart).Value = "N.D.";
                            worksheet.Cell("L" + rowstart).Value = "N.D.";
                            worksheet.Cell("M" + rowstart).Value = "N.D.";
                            worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2EFDA");
                            worksheet.Cell("N" + rowstart).Value = "N.D.";
                            worksheet.Cell("N" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                            worksheet.Cell("O" + rowstart).Value = "N.D.";
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorGeneral> indicadores = await _kpiRepository.ListarKpisReporteIndicadorGeneralAsync(filas.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorGeneral> indicatorsamb = indicadores.Where(i => i.IdIndicador == 1).ToList();
                            KpiReporteIndicadorGeneral indicatoramb = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsamb.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsamb.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsamb.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorstec = indicadores.Where(i => i.IdIndicador == 2).ToList();
                            KpiReporteIndicadorGeneral indicatortec = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorstec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorstec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorstec.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsdel = indicadores.Where(i => i.IdIndicador == 3).ToList();
                            KpiReporteIndicadorGeneral indicatordel = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsdel.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdel.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdel.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsdat = indicadores.Where(i => i.IdIndicador == 4).ToList();
                            KpiReporteIndicadorGeneral indicatordat = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsdat.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdat.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdat.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorscon = indicadores.Where(i => i.IdIndicador == 5).ToList();
                            KpiReporteIndicadorGeneral indicatorcon = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorscon.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorscon.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorscon.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsinf = indicadores.Where(i => i.IdIndicador == 6).ToList();
                            KpiReporteIndicadorGeneral indicatorinf = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsinf.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsinf.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsinf.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatoramb == null ? 0 : indicatoramb.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatortec == null ? 0 : indicatortec.CsCalculated;
                            worksheet.Cell("H" + rowstart).Value = indicatordel == null ? 0 : indicatordel.CsCalculated;
                            worksheet.Cell("I" + rowstart).Value = fila.CsAsesorCalculado;
                            worksheet.Cell("I" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2EFDA");
                            worksheet.Cell("J" + rowstart).Value = indicatordat == null ? 0 : indicatordat.CsCalculated;
                            worksheet.Cell("K" + rowstart).Value = indicatorcon == null ? 0 : indicatorcon.CsCalculated;
                            worksheet.Cell("L" + rowstart).Value = indicatorinf == null ? 0 : indicatorinf.CsCalculated;
                            worksheet.Cell("M" + rowstart).Value = fila.CsEntregaCalculado;
                            worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2EFDA");
                            worksheet.Cell("N" + rowstart).Value = fila.CsCalculado;
                            worksheet.Cell("N" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                            worksheet.Cell("O" + rowstart).Value = npscalculado;
                            worksheet.Range($"F{rowstart}:O{rowstart}").Style.NumberFormat.Format = "0.0%";
                        }
                        worksheet.Range($"A{rowstart}:O{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Range($"A{rowstart}:O{rowstart}").Style.Font.FontSize = 10;
                    }
                    else
                    {
                        worksheet.Cell("Q" + 1).Value = datetime_;
                        worksheet.Cell("Q" + 2).Value = periodlabel;
                        if (fila == null || fila.Cantidad == 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                            worksheet.Cell("H" + rowstart).Value = "N.D.";
                            worksheet.Cell("I" + rowstart).Value = "N.D.";
                            worksheet.Cell("J" + rowstart).Value = "N.D.";
                            worksheet.Cell("K" + rowstart).Value = "N.D.";
                            worksheet.Cell("L" + rowstart).Value = "N.D.";
                            worksheet.Range($"F{rowstart}:L{rowstart}").Style.Fill.BackgroundColor = XLColor.FromHtml("#C6E0B4");
                            worksheet.Cell("M" + rowstart).Value = "N.D.";
                            worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFE699");
                            worksheet.Cell("N" + rowstart).Value = "N.D.";
                            worksheet.Cell("N" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#C6E0B4");
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorGeneral> indicadores = await _kpiRepository.ListarKpisReporteIndicadorGeneralAsync(filas.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorGeneral> indicatorspro = indicadores.Where(i => i.IdIndicador == 7).ToList();
                            KpiReporteIndicadorGeneral indicatorpro = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorspro.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorspro.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorspro.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsadv = indicadores.Where(i => i.IdIndicador == 8).ToList();
                            KpiReporteIndicadorGeneral indicatoradv = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsadv.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsadv.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsadv.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsrec = indicadores.Where(i => i.IdIndicador == 9).ToList();
                            KpiReporteIndicadorGeneral indicatorrec = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsrec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsrec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsrec.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsser = indicadores.Where(i => i.IdIndicador == 10).ToList();
                            KpiReporteIndicadorGeneral indicatorser = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsser.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsser.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsser.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsdel = indicadores.Where(i => i.IdIndicador == 11).ToList();
                            KpiReporteIndicadorGeneral indicatordel = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsdel.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdel.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdel.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsins = indicadores.Where(i => i.IdIndicador == 12).ToList();
                            KpiReporteIndicadorGeneral indicatorins = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsins.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsins.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsins.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatorpro == null ? 0 : indicatorpro.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatoradv == null ? 0 : indicatoradv.CsCalculated;
                            worksheet.Cell("H" + rowstart).Value = indicatoradv == null ? 0 : indicatoradv.CsCalculated;
                            worksheet.Range($"F{rowstart}:L{rowstart}").Style.Fill.BackgroundColor = XLColor.FromHtml("#C6E0B4");
                            worksheet.Cell("I" + rowstart).Value = indicatorrec == null ? 0 : indicatorrec.CsCalculated;
                            worksheet.Cell("J" + rowstart).Value = indicatorser == null ? 0 : indicatorser.CsCalculated;
                            worksheet.Cell("K" + rowstart).Value = indicatordel == null ? 0 : indicatordel.CsCalculated;
                            worksheet.Cell("L" + rowstart).Value = indicatorins == null ? 0 : indicatorins.CsCalculated;
                            worksheet.Cell("M" + rowstart).Value = fila.CsCalculado;
                            worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFE699");
                            worksheet.Cell("N" + rowstart).Value = npscalculado;
                            worksheet.Range($"F{rowstart}:N{rowstart}").Style.NumberFormat.Format = "0.0%";
                            worksheet.Cell("N" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#C6E0B4");
                        }
                        worksheet.Range($"A{rowstart}:N{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Range($"A{rowstart}:N{rowstart}").Style.Font.FontSize = 10;
                    }
                    rowstart++;
                }
                rowstart++;
                IEnumerable<Region> regiones = await _empresaRepository.ListarRegionesAsync();
                regiones = regiones
                    .OrderBy(r => r.Nombre);
                if (!request.IdLocalidad.HasValue && !request.IdConcesionario.HasValue)
                {
                    IEnumerable<KpiReporteGeneral> kpi_regiones = await _kpiRepository.ListarKpisReporteGeneralRegionAsync(request);
                    kpi_regiones = kpi_regiones
                        .OrderBy(kpi => kpi.IdRegionNavigation.Nombre);
                    if (area.Nombre == "Ventas")
                    {
                        worksheet.Cell("D" + rowstart).Value = "Regiòn";
                        worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("D" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("E" + rowstart).Value = "Muestra";
                        worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#595959");
                        worksheet.Cell("E" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("F" + rowstart).Value = "AMABILIDAD CORTESÍA";
                        worksheet.Cell("F" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("G" + rowstart).Value = "EXPLICACIÓN TÉCNICA";
                        worksheet.Cell("G" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("H" + rowstart).Value = "COMUNICACIÓN PROCESO ENTREGA";
                        worksheet.Cell("H" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("I" + rowstart).Value = "SSI ASESOR";
                        worksheet.Cell("I" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#595959");
                        worksheet.Cell("I" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("J" + rowstart).Value = "CUMPLIMIENTO FECHA Y HORA";
                        worksheet.Cell("J" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("K" + rowstart).Value = "CONDICIONES ACORDADAS";
                        worksheet.Cell("K" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("L" + rowstart).Value = "INFORMACIÓN DE GARANTÍA";
                        worksheet.Cell("L" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("M" + rowstart).Value = "SSI ENTREGA";
                        worksheet.Cell("M" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#595959");
                        worksheet.Cell("N" + rowstart).Value = "SSI CALCULADO";
                        worksheet.Cell("N" + rowstart).Style.Font.FontColor = XLColor.Black;
                        worksheet.Cell("N" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                        worksheet.Cell("O" + rowstart).Value = "NPS";
                        worksheet.Cell("O" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("O" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Range($"D{rowstart}:O{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        rowstart++;
                        int index_color = 0;
                        foreach (Region region in regiones)
                        {
                            if (region.Id == new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))
                            {
                                continue;
                            }
                            List<KpiReporteGeneral> filas = kpi_regiones.Where(f => f.IdRegion == region.Id).ToList();
                            KpiReporteGeneral fila = new KpiReporteGeneral()
                            {
                                Cantidad = filas.Sum(f => f.Cantidad),
                                CsAsesorCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsEntregaCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CantidadPromotor = filas.Sum(f => f.CantidadPromotor),
                                CantidadNeutral = filas.Sum(f => f.CantidadNeutral),
                                CantidadDetractor = filas.Sum(f => f.CantidadDetractor)
                            };
                            decimal npscalculado_region = fila.CantidadPromotor - fila.CantidadDetractor < 0 || fila.Cantidad <= 0 ? 0 : (decimal)((fila.CantidadPromotor - fila.CantidadDetractor) ?? 0) / ((fila.CantidadPromotor + fila.CantidadNeutral + fila.CantidadDetractor) ?? 1);
                            string regioncolor = colors[index_color];
                            worksheet.Cell("D" + rowstart).Value = region.Nombre ?? "";
                            worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(regioncolor);
                            worksheet.Cell("E" + rowstart).Value = fila.Cantidad;
                            worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(regioncolor);
                            if (fila.Cantidad == 0)
                            {
                                worksheet.Cell("F" + rowstart).Value = "N.D.";
                                worksheet.Cell("G" + rowstart).Value = "N.D.";
                                worksheet.Cell("H" + rowstart).Value = "N.D.";
                                worksheet.Cell("I" + rowstart).Value = "N.D.";
                                worksheet.Cell("J" + rowstart).Value = "N.D.";
                                worksheet.Cell("K" + rowstart).Value = "N.D.";
                                worksheet.Cell("L" + rowstart).Value = "N.D.";
                                worksheet.Cell("M" + rowstart).Value = "N.D.";
                                worksheet.Cell("N" + rowstart).Value = "N.D.";
                            }
                            else
                            {
                                IEnumerable<KpiReporteIndicadorGeneral> indicadores = await _kpiRepository.ListarKpisReporteIndicadorGeneralAsync(filas.Select(f => f.Id).ToList());
                                List<KpiReporteIndicadorGeneral> indicatorsamb = indicadores.Where(i => i.IdIndicador == 1).ToList();
                                KpiReporteIndicadorGeneral indicatoramb = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsamb.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsamb.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsamb.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorstec = indicadores.Where(i => i.IdIndicador == 2).ToList();
                                KpiReporteIndicadorGeneral indicatortec = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorstec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorstec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorstec.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsdel = indicadores.Where(i => i.IdIndicador == 3).ToList();
                                KpiReporteIndicadorGeneral indicatordel = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsdel.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdel.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdel.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsdat = indicadores.Where(i => i.IdIndicador == 4).ToList();
                                KpiReporteIndicadorGeneral indicatordat = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsdat.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdat.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdat.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorscon = indicadores.Where(i => i.IdIndicador == 5).ToList();
                                KpiReporteIndicadorGeneral indicatorcon = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorscon.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorscon.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorscon.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsinf = indicadores.Where(i => i.IdIndicador == 6).ToList();
                                KpiReporteIndicadorGeneral indicatorinf = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsinf.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsinf.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsinf.Sum(i => i.Cantidad ?? 0))
                                };
                                worksheet.Cell("F" + rowstart).Value = indicatoramb == null ? 0 : indicatoramb.CsCalculated;
                                worksheet.Cell("G" + rowstart).Value = indicatortec == null ? 0 : indicatortec.CsCalculated;
                                worksheet.Cell("H" + rowstart).Value = indicatordel == null ? 0 : indicatordel.CsCalculated;
                                worksheet.Cell("I" + rowstart).Value = fila.CsAsesorCalculado;
                                worksheet.Cell("J" + rowstart).Value = indicatordat == null ? 0 : indicatordat.CsCalculated;
                                worksheet.Cell("K" + rowstart).Value = indicatorcon == null ? 0 : indicatorcon.CsCalculated;
                                worksheet.Cell("L" + rowstart).Value = indicatorinf == null ? 0 : indicatorinf.CsCalculated;
                                worksheet.Cell("M" + rowstart).Value = fila.CsEntregaCalculado;
                                worksheet.Cell("N" + rowstart).Value = fila.CsCalculado;
                                worksheet.Cell("O" + rowstart).Value = npscalculado_region;
                                worksheet.Range($"F{rowstart}:O{rowstart}").Style.NumberFormat.Format = "0.0%";
                            }
                            worksheet.Range($"D{rowstart}:O{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            worksheet.Range($"D{rowstart}:O{rowstart}").Style.Font.FontSize = 10;
                            rowstart++;
                            index_color++;
                        }
                        List<KpiReporteGeneral> filas_nacional = kpi_regiones.Where(kpi => kpi.IdRegion.Equals(new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))).ToList();
                        KpiReporteGeneral fila_nacional = new KpiReporteGeneral()
                        {
                            Cantidad = filas_nacional.Sum(f => f.Cantidad),
                            CsAsesorCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsEntregaCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CantidadPromotor = filas_nacional.Sum(f => f.CantidadPromotor),
                            CantidadNeutral = filas_nacional.Sum(f => f.CantidadNeutral),
                            CantidadDetractor = filas_nacional.Sum(f => f.CantidadDetractor)
                        };
                        decimal npscalculado = fila_nacional.CantidadPromotor - fila_nacional.CantidadDetractor < 0 || fila_nacional.Cantidad <= 0 ? 0 : (decimal)((fila_nacional.CantidadPromotor - fila_nacional.CantidadDetractor) ?? 0) / ((fila_nacional.CantidadPromotor + fila_nacional.CantidadNeutral + fila_nacional.CantidadDetractor) ?? 1);
                        worksheet.Cell("D" + rowstart).Value = "NACIONAL";
                        worksheet.Cell("E" + rowstart).Value = fila_nacional?.Cantidad;
                        if (fila_nacional == null || fila_nacional.Cantidad == 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                            worksheet.Cell("H" + rowstart).Value = "N.D.";
                            worksheet.Cell("I" + rowstart).Value = "N.D.";
                            worksheet.Cell("J" + rowstart).Value = "N.D.";
                            worksheet.Cell("K" + rowstart).Value = "N.D.";
                            worksheet.Cell("L" + rowstart).Value = "N.D.";
                            worksheet.Cell("M" + rowstart).Value = "N.D.";
                            worksheet.Cell("N" + rowstart).Value = "N.D.";
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorGeneral> indicadores = await _kpiRepository.ListarKpisReporteIndicadorGeneralAsync(filas_nacional.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorGeneral> indicatorsamb = indicadores.Where(i => i.IdIndicador == 1).ToList();
                            KpiReporteIndicadorGeneral indicatoramb = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsamb.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsamb.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsamb.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorstec = indicadores.Where(i => i.IdIndicador == 2).ToList();
                            KpiReporteIndicadorGeneral indicatortec = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorstec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorstec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorstec.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsdel = indicadores.Where(i => i.IdIndicador == 3).ToList();
                            KpiReporteIndicadorGeneral indicatordel = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsdel.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdel.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdel.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsdat = indicadores.Where(i => i.IdIndicador == 4).ToList();
                            KpiReporteIndicadorGeneral indicatordat = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsdat.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdat.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdat.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorscon = indicadores.Where(i => i.IdIndicador == 5).ToList();
                            KpiReporteIndicadorGeneral indicatorcon = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorscon.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorscon.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorscon.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsinf = indicadores.Where(i => i.IdIndicador == 6).ToList();
                            KpiReporteIndicadorGeneral indicatorinf = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsinf.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsinf.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsinf.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatoramb == null ? 0 : indicatoramb.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatortec == null ? 0 : indicatortec.CsCalculated;
                            worksheet.Cell("H" + rowstart).Value = indicatordel == null ? 0 : indicatordel.CsCalculated;
                            worksheet.Cell("I" + rowstart).Value = fila_nacional.CsAsesorCalculado;
                            worksheet.Cell("J" + rowstart).Value = indicatordat == null ? 0 : indicatordat.CsCalculated;
                            worksheet.Cell("K" + rowstart).Value = indicatorcon == null ? 0 : indicatorcon.CsCalculated;
                            worksheet.Cell("L" + rowstart).Value = indicatorinf == null ? 0 : indicatorinf.CsCalculated;
                            worksheet.Cell("M" + rowstart).Value = fila_nacional.CsEntregaCalculado;
                            worksheet.Cell("N" + rowstart).Value = fila_nacional.CsCalculado;
                            worksheet.Cell("O" + rowstart).Value = npscalculado;
                            worksheet.Range($"F{rowstart}:O{rowstart}").Style.NumberFormat.Format = "0.0%";
                        }
                        worksheet.Range($"D{rowstart}:O{rowstart}").Style.Fill.BackgroundColor = XLColor.FromHtml("#9BC2E6");
                        worksheet.Range($"D{rowstart}:O{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Range($"D{rowstart}:O{rowstart}").Style.Font.FontSize = 10;
                    }
                    else
                    {
                        worksheet.Cell("D" + rowstart).Value = "Regiòn";
                        worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("D" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("E" + rowstart).Value = "Muestra";
                        worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#595959");
                        worksheet.Cell("E" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("F" + rowstart).Value = "Programación de Citas";
                        worksheet.Cell("F" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("F" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("G" + rowstart).Value = "Asesor de Servicios";
                        worksheet.Cell("G" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("G" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("H" + rowstart).Value = "CS ASESOR";
                        worksheet.Cell("H" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#595959");
                        worksheet.Cell("H" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("I" + rowstart).Value = "Recepción de Vehículo";
                        worksheet.Cell("I" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("I" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("J" + rowstart).Value = "Calidad del Trabajo";
                        worksheet.Cell("J" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("J" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("K" + rowstart).Value = "Entrega del Vehículo";
                        worksheet.Cell("K" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("K" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("L" + rowstart).Value = "Instalaciones";
                        worksheet.Cell("L" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("L" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell("M" + rowstart).Value = "CS CALCULADO";
                        worksheet.Cell("M" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFC000");
                        worksheet.Cell("N" + rowstart).Value = "NPS";
                        worksheet.Cell("N" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml("#002060");
                        worksheet.Cell("N" + rowstart).Style.Font.FontColor = XLColor.White;
                        worksheet.Range($"D{rowstart}:N{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        rowstart++;
                        int index_color = 0;
                        foreach (Region region in regiones)
                        {
                            if (region.Id == new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))
                            {
                                continue;
                            }
                            List<KpiReporteGeneral> filas = kpi_regiones.Where(f => f.IdRegion == region.Id).ToList();
                            KpiReporteGeneral fila = new KpiReporteGeneral()
                            {
                                Cantidad = filas.Sum(f => f.Cantidad),
                                CsAsesorCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsEntregaCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CsCalculado = filas.Sum(f => f.Cantidad) <= 0 ? 0 : (filas.Sum(f => f.Cantidad * f.CsCalculado)) / (filas.Sum(f => f.Cantidad)),
                                CantidadPromotor = filas.Sum(f => f.CantidadPromotor),
                                CantidadNeutral = filas.Sum(f => f.CantidadNeutral),
                                CantidadDetractor = filas.Sum(f => f.CantidadDetractor)
                            };
                            decimal npscalculado_region = fila.CantidadPromotor - fila.CantidadDetractor < 0 || fila.Cantidad <= 0 ? 0 : (decimal)((fila.CantidadPromotor - fila.CantidadDetractor) ?? 0) / ((fila.CantidadPromotor + fila.CantidadNeutral + fila.CantidadDetractor) ?? 1);
                            string regioncolor = colors[index_color];
                            worksheet.Cell("D" + rowstart).Value = region.Nombre ?? "";
                            worksheet.Cell("D" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(regioncolor);
                            worksheet.Cell("E" + rowstart).Value = fila.Cantidad;
                            worksheet.Cell("E" + rowstart).Style.Fill.BackgroundColor = XLColor.FromHtml(regioncolor);
                            if (fila.Cantidad == 0)
                            {
                                worksheet.Cell("F" + rowstart).Value = "N.D.";
                                worksheet.Cell("G" + rowstart).Value = "N.D.";
                                worksheet.Cell("H" + rowstart).Value = "N.D.";
                                worksheet.Cell("I" + rowstart).Value = "N.D.";
                                worksheet.Cell("J" + rowstart).Value = "N.D.";
                                worksheet.Cell("K" + rowstart).Value = "N.D.";
                                worksheet.Cell("L" + rowstart).Value = "N.D.";
                                worksheet.Cell("M" + rowstart).Value = "N.D.";
                                worksheet.Cell("N" + rowstart).Value = "N.D.";
                            }
                            else
                            {
                                IEnumerable<KpiReporteIndicadorGeneral> indicadores = await _kpiRepository.ListarKpisReporteIndicadorGeneralAsync(filas.Select(f => f.Id).ToList());
                                List<KpiReporteIndicadorGeneral> indicatorspro = indicadores.Where(i => i.IdIndicador == 7).ToList();
                                KpiReporteIndicadorGeneral indicatorpro = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorspro.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorspro.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorspro.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsadv = indicadores.Where(i => i.IdIndicador == 8).ToList();
                                KpiReporteIndicadorGeneral indicatoradv = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsadv.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsadv.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsadv.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsrec = indicadores.Where(i => i.IdIndicador == 9).ToList();
                                KpiReporteIndicadorGeneral indicatorrec = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsrec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsrec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsrec.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsser = indicadores.Where(i => i.IdIndicador == 10).ToList();
                                KpiReporteIndicadorGeneral indicatorser = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsser.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsser.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsser.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsdel = indicadores.Where(i => i.IdIndicador == 11).ToList();
                                KpiReporteIndicadorGeneral indicatordel = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsdel.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdel.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdel.Sum(i => i.Cantidad ?? 0))
                                };
                                List<KpiReporteIndicadorGeneral> indicatorsins = indicadores.Where(i => i.IdIndicador == 12).ToList();
                                KpiReporteIndicadorGeneral indicatorins = new KpiReporteIndicadorGeneral()
                                {
                                    CsCalculated = indicatorsins.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsins.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsins.Sum(i => i.Cantidad ?? 0))
                                };
                                worksheet.Cell("F" + rowstart).Value = indicatorpro == null ? 0 : indicatorpro.CsCalculated;
                                worksheet.Cell("G" + rowstart).Value = indicatoradv == null ? 0 : indicatoradv.CsCalculated;
                                worksheet.Cell("H" + rowstart).Value = indicatoradv == null ? 0 : indicatoradv.CsCalculated;
                                worksheet.Cell("I" + rowstart).Value = indicatorrec == null ? 0 : indicatorrec.CsCalculated;
                                worksheet.Cell("J" + rowstart).Value = indicatorser == null ? 0 : indicatorser.CsCalculated;
                                worksheet.Cell("K" + rowstart).Value = indicatordel == null ? 0 : indicatordel.CsCalculated;
                                worksheet.Cell("L" + rowstart).Value = indicatorins == null ? 0 : indicatorins.CsCalculated;
                                worksheet.Cell("M" + rowstart).Value = fila.CsCalculado;
                                worksheet.Cell("N" + rowstart).Value = npscalculado_region;
                            }
                            worksheet.Range($"D{rowstart}:N{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            worksheet.Range($"D{rowstart}:N{rowstart}").Style.Font.FontSize = 10;
                            rowstart++;
                            index_color++;
                        }
                        List<KpiReporteGeneral> filas_nacional = kpi_regiones.Where(kpi => kpi.IdRegion.Equals(new Guid("F407550E-3A62-4AF9-ACFD-B4582EC9D85A"))).ToList();
                        KpiReporteGeneral fila_nacional = new KpiReporteGeneral()
                        {
                            Cantidad = filas_nacional.Sum(f => f.Cantidad),
                            CsAsesorCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsAsesorCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsEntregaCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsEntregaCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CsCalculado = filas_nacional.Sum(f => f.Cantidad) <= 0 ? 0 : (filas_nacional.Sum(f => f.Cantidad * f.CsCalculado)) / (filas_nacional.Sum(f => f.Cantidad)),
                            CantidadPromotor = filas_nacional.Sum(f => f.CantidadPromotor),
                            CantidadNeutral = filas_nacional.Sum(f => f.CantidadNeutral),
                            CantidadDetractor = filas_nacional.Sum(f => f.CantidadDetractor)
                        };
                        decimal npscalculado = fila_nacional.CantidadPromotor - fila_nacional.CantidadDetractor < 0 || fila_nacional.Cantidad <= 0 ? 0 : (decimal)((fila_nacional.CantidadPromotor - fila_nacional.CantidadDetractor) ?? 0) / ((fila_nacional.CantidadPromotor + fila_nacional.CantidadNeutral + fila_nacional.CantidadDetractor) ?? 1);
                        worksheet.Cell("D" + rowstart).Value = "NACIONAL";
                        worksheet.Cell("E" + rowstart).Value = fila_nacional?.Cantidad;
                        if (fila_nacional == null || fila_nacional.Cantidad == 0)
                        {
                            worksheet.Cell("F" + rowstart).Value = "N.D.";
                            worksheet.Cell("G" + rowstart).Value = "N.D.";
                            worksheet.Cell("H" + rowstart).Value = "N.D.";
                            worksheet.Cell("I" + rowstart).Value = "N.D.";
                            worksheet.Cell("J" + rowstart).Value = "N.D.";
                            worksheet.Cell("K" + rowstart).Value = "N.D.";
                            worksheet.Cell("L" + rowstart).Value = "N.D.";
                            worksheet.Cell("M" + rowstart).Value = "N.D.";
                            worksheet.Cell("N" + rowstart).Value = "N.D.";
                        }
                        else
                        {
                            IEnumerable<KpiReporteIndicadorGeneral> indicadores = await _kpiRepository.ListarKpisReporteIndicadorGeneralAsync(filas_nacional.Select(f => f.Id).ToList());
                            List<KpiReporteIndicadorGeneral> indicatorspro = indicadores.Where(i => i.IdIndicador == 7).ToList();
                            KpiReporteIndicadorGeneral indicatorpro = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorspro.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorspro.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorspro.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsadv = indicadores.Where(i => i.IdIndicador == 8).ToList();
                            KpiReporteIndicadorGeneral indicatoradv = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsadv.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsadv.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsadv.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsrec = indicadores.Where(i => i.IdIndicador == 9).ToList();
                            KpiReporteIndicadorGeneral indicatorrec = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsrec.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsrec.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsrec.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsser = indicadores.Where(i => i.IdIndicador == 10).ToList();
                            KpiReporteIndicadorGeneral indicatorser = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsser.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsser.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsser.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsdel = indicadores.Where(i => i.IdIndicador == 11).ToList();
                            KpiReporteIndicadorGeneral indicatordel = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsdel.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsdel.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsdel.Sum(i => i.Cantidad ?? 0))
                            };
                            List<KpiReporteIndicadorGeneral> indicatorsins = indicadores.Where(i => i.IdIndicador == 12).ToList();
                            KpiReporteIndicadorGeneral indicatorins = new KpiReporteIndicadorGeneral()
                            {
                                CsCalculated = indicatorsins.Sum(i => i.Cantidad ?? 0) <= 0 ? 0 : (indicatorsins.Sum(i => i.Cantidad * i.CsCalculated ?? 0)) / (indicatorsins.Sum(i => i.Cantidad ?? 0))
                            };
                            worksheet.Cell("F" + rowstart).Value = indicatorpro == null ? 0 : indicatorpro.CsCalculated;
                            worksheet.Cell("G" + rowstart).Value = indicatoradv == null ? 0 : indicatoradv.CsCalculated;
                            worksheet.Cell("H" + rowstart).Value = indicatoradv == null ? 0 : indicatoradv.CsCalculated;
                            worksheet.Cell("I" + rowstart).Value = indicatorrec == null ? 0 : indicatorrec.CsCalculated;
                            worksheet.Cell("J" + rowstart).Value = indicatorser == null ? 0 : indicatorser.CsCalculated;
                            worksheet.Cell("K" + rowstart).Value = indicatordel == null ? 0 : indicatordel.CsCalculated;
                            worksheet.Cell("L" + rowstart).Value = indicatorins == null ? 0 : indicatorins.CsCalculated;
                            worksheet.Cell("M" + rowstart).Value = fila_nacional.CsCalculado;
                            worksheet.Cell("N" + rowstart).Value = npscalculado;
                            worksheet.Range($"F{rowstart}:N{rowstart}").Style.NumberFormat.Format = "0.0%";
                        }
                        worksheet.Range($"D{rowstart}:N{rowstart}").Style.Fill.BackgroundColor = XLColor.FromHtml("#9BC2E6");
                        worksheet.Range($"D{rowstart}:N{rowstart}").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Range($"D{rowstart}:N{rowstart}").Style.Font.FontSize = 10;
                    }
                }
                worksheet.Rows().AdjustToContents();
                using var memoryStream = new MemoryStream();
                workbook.SaveAs(memoryStream);
                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<byte[]> DescargarReporteExcelHotAlertAsync(ListEncuestaRequest request)
        {
            string? assemblyName = _assembly.GetName().Name;
            if (assemblyName == null)
            {
                throw new Exception("Proyecto no encontrado");
            }
            TimeZoneInfo peruTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
            string datetime_ = TimeZoneInfo
                .ConvertTimeFromUtc(DateTime.UtcNow, peruTimeZone)
                .ToString("dd/MM/yyyy HH:mm:ss");
            string periodlabel = "";
            string yearlabel = "";
            List<PeriodoResponse> periods = new List<PeriodoResponse>();
            if (request.Mes.HasValue)
            {
                periods = [new PeriodoResponse() {
                    Anio = request.Anio,
                    Meses = [request.Mes.Value]
                }];
            }
            else
            {
                ListMesRequest mes_request = new ListMesRequest()
                {
                    IdMarca = request.IdMarca,
                    IdEstudio = request.IdEstudio,
                    IdArea = request.IdArea,
                    IdConcesionario = request.IdConcesionario,
                    IdAsesor = request.IdAsesor,
                    IdEstadoAtencion = request.IdEstadoAtencion,
                    Anio = request.Anio
                };
                IEnumerable<int> meses = await _filtroRepository.ListarMesAsync(mes_request);
                foreach(int mes  in meses)
                {
                    periods.Add(new PeriodoResponse()
                    {
                        Anio = request.Anio,
                        Meses = [mes]
                    });
                }
            }
            foreach (PeriodoResponse period in periods)
            {
                if (yearlabel == period.Anio.ToString())
                {
                    periodlabel += " - ";
                }
                periodlabel += $"{period.Etiqueta}";
                yearlabel = period.Anio.ToString();
            }
            if (periods[0].Meses?.Count < 12)
            {
                periodlabel += $" del {periods[0].Anio}";
            }
            IEnumerable<Encuesta> encuestas = await _encuestaRepository.ListarAsync(request);
            string templateFileName = "Plantilla_Reporte_Hot_Alerts.xlsx";
            string resourcePath = $"{assemblyName}.Templates.{templateFileName}";
            using Stream? stream = _assembly.GetManifestResourceStream(resourcePath);
            if (stream == null)
            {
                throw new FileNotFoundException($"Plantilla '{resourcePath}' no encontrada. ");
            }
            XLWorkbook workbook = new XLWorkbook(stream);
            IXLWorksheet worksheet_table = workbook.Worksheet("Tabla");
            IXLWorksheet worksheet_n_d = workbook.Worksheet("Neutrales-Detractores");
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            if(area == null)
            {
                throw new Exception("Area no encontrada.");
            }
            if (area.Nombre == "Ventas")
            {
                worksheet_table.Cell("C3").Value = "Serie";
            }
            int rowstart = 4;
            worksheet_table.Cell("L" + 1).Value = datetime_;
            worksheet_table.Cell("L" + 2).Value = periodlabel;
            foreach (Encuesta encuesta in encuestas)
            {
                worksheet_table.Cell("B" + rowstart).Value = encuesta.IdAtencionNavigation.FechaApertura ?? encuesta.IdAtencionNavigation.FechaEntrega;
                worksheet_table.Cell("B" + rowstart).Style.NumberFormat.Format = "dd/MM/yyyy";
                worksheet_table.Cell("C" + rowstart).Value = $"{encuesta.IdAtencionNavigation.IdConcesionarioNavigation?.Nombre} {encuesta.IdAtencionNavigation.IdConcesionarioNavigation?.Localidad}" ?? "";
                worksheet_table.Cell("D" + rowstart).Value = area.Nombre == "Servicios" ? encuesta.IdAtencionNavigation.NumeroOt : encuesta.IdAtencionNavigation.Serie;
                worksheet_table.Cell("E" + rowstart).Value = encuesta.IdAtencionNavigation.Cliente;
                worksheet_table.Cell("F" + rowstart).Value = encuesta.IdAtencionNavigation.Modelo + " - " + encuesta.IdAtencionNavigation.Placa;
                worksheet_table.Cell("G" + rowstart).Value = encuesta.IdAtencionNavigation.IdAsesorNavigation?.NombreCompleto;
                HotAlert? alerta = await _encuestaRepository.BuscarHotAlertAsync(encuesta.Id);
                if (alerta == null)
                {
                    worksheet_table.Cell("H" + rowstart).Value = "";
                    worksheet_table.Cell("I" + rowstart).Value = "";
                }
                else
                {
                    worksheet_table.Cell("H" + rowstart).Value = alerta.Nota;
                    worksheet_table.Cell("H" + rowstart).Style.NumberFormat.Format = "0";
                    worksheet_table.Cell("I" + rowstart).Value = alerta.Mensaje ?? "";
                }
                rowstart++;
            }
            string title = "";
            if (request.IdAsesor.HasValue)
            {
                Asesor? asesor = await _asesorRepository.BuscarAsync(request.IdAsesor.Value);
                title += asesor?.NombreCompleto;
            }
            else
            {
                title += "Todos los asesores";
            }
            title += " ";
            if (request.IdConcesionario.HasValue)
            {
                Concesionario? concesionario = await _empresaRepository.BuscarConcesionarioAsync(request.IdConcesionario.Value);
                title += $"{concesionario?.Nombre} {concesionario?.Localidad}";
            }
            else
            {
                title += "Todos los concesionarios";
            }
            worksheet_n_d.Cell("B3").Value = title;
            rowstart = 6;
            var cultureEs = new CultureInfo("es-ES");
            IEnumerable<Respuesta> respuestas = await _encuestaRepository.ListarRespuestasNpsAsync(request);
            foreach (PeriodoResponse periodo_ in periods)
            {
                PeriodoRequest periodo = new PeriodoRequest()
                {
                    Anio = periodo_.Anio,
                    Meses = periodo_.Meses ?? []
                };
                IEnumerable<Respuesta> respuestas_nps = respuestas
                    .Where(r => (r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas"
                                           && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega != null
                                           && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega >= periodo.FechaInicio
                                           && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega <= periodo.FechaFin) ||
                                           (r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios"
                                           && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura != null
                                           && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura >= periodo.FechaInicio
                                           && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura <= periodo.FechaFin));
                int neutros = respuestas_nps.Count(r => r.TipoCliente == "N");
                int detractores = respuestas_nps.Count(r => r.TipoCliente == "D");
                worksheet_n_d.Cell("C" + rowstart).Value = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                worksheet_n_d.Cell("D" + rowstart).Value = neutros;
                worksheet_n_d.Cell("E" + rowstart).Value = detractores;
                worksheet_n_d.Range($"D{rowstart}:E{rowstart}").Style.NumberFormat.Format = "0";
                rowstart++;
            }
            worksheet_table.Rows().AdjustToContents();
            using var memoryStream = new MemoryStream();
            workbook.SaveAs(memoryStream);
            return memoryStream.ToArray();
        }

        public async Task<byte[]> DescargarReportePdfAsesorAsync(KpiAsesorRequest request)
        {
            using var stream = new MemoryStream();
            using var writer = new PdfWriter(stream);
            using var pdf = new PdfDocument(writer);
            using var document = new Document(pdf);
            document.SetMargins(15, 15, 15, 15);
            await AgregarEncabezadoAsync(document, request);
            await AgregarGarficosIndicadorAsync(document, request);
            await AddHorizontalBarsAdviser(document, request);
            AddFooter(document);
            document.Close();
            return stream.ToArray();
        }

        public async Task<byte[]> DescargarReportePdfConcesionarioAsync(KpiConcesionarioRequest request)
        {
            using var stream = new MemoryStream();
            using var writer = new PdfWriter(stream);
            using var pdf = new PdfDocument(writer);
            using var document = new Document(pdf);
            document.SetMargins(15, 15, 15, 15);
            await AgregarEncabezadoAsync(document, request);
            await AgregarGarficosIndicadorAsync(document, request);
            await AgregarBarrasHorizontalesAsync(document, request);
            AddFooter(document);
            document.Close();

            return stream.ToArray();
        }

        public async Task<byte[]> DescargarReportePdfHotAlertAsync(ListEncuestaRequest request)
        {
            var cultureEs = new CultureInfo("es-ES");
            IEnumerable<Encuesta> encuestas = await _encuestaRepository.ListarAsync(request);
            IEnumerable<Respuesta> respuestas = await _encuestaRepository.ListarRespuestasNpsAsync(request);
            var grupos_meses = respuestas.GroupBy(r => r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Ventas" && r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega.HasValue
                                                        ? r.IdEncuestaNavigation.IdAtencionNavigation.FechaEntrega.Value.Month
                                                        : r.IdEncuestaNavigation.IdAtencionNavigation.IdAreaNavigation.Nombre == "Servicios" && r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura.HasValue
                                                        ? r.IdEncuestaNavigation.IdAtencionNavigation.FechaApertura.Value.Month : request.Anio)
                .Select(r => new
                {
                    r.Key,
                    Respuestas = r.ToList()
                });
            List<BarraApiladaResponse> barras = new List<BarraApiladaResponse>();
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
                        Etiqueta = "Neutros",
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
                if( detractores + neutros > 0)
                {
                    barras.Add(barra);
                }
            }
            using var stream = new MemoryStream();
            using var writer = new PdfWriter(stream);
            using var pdf = new PdfDocument(writer);
            using var document = new Document(pdf);
            document.SetMargins(15, 15, 15, 15);
            await AgregarEncabezadoAsync(document, request);
            AgregarGraficoBarraApilada(document, barras);
            await AgregarTablaAsync(document, encuestas);
            AddFooter(document);
            document.Close();
            return stream.ToArray();
        }

        #region Métodos privados

        // ── Carga paralela de entidades base ──────────────────────────────────────
        private async Task<(Marca, Estudio, Area)> CargarEntidadesBaseAsync(CargaBaseRequest request)
        {
            var marcaTask = _empresaRepository.BuscarMarcaAsync(request.IdMarca);
            var estudioTask = _empresaRepository.BuscarEstudioAsync(request.IdEstudio);
            var areaTask = _empresaRepository.BuscarAreaAsync(request.IdArea);

            await Task.WhenAll(marcaTask, estudioTask, areaTask);

            return (
                await marcaTask ?? throw new Exception("Marca no encontrada."),
                await estudioTask ?? throw new Exception("Estudio no encontrado."),
                await areaTask ?? throw new Exception("Area no encontrada.")
            );
        }

        // ── Upsert de asesor (insert o update) ───────────────────────────────────
        private async Task<Asesor> UpsertAsesorAsync(
            string dniNombre, FilaExcel fila, Concesionario concesionario, Area area, Localidad local)
        {
            Asesor? asesor = await _asesorRepository.BuscarAsync(dniNombre);

            if (asesor == null)
            {
                await _asesorRepository.AgregarAsync(new AddAsesorRequest
                {
                    IdConcesionario = concesionario.Id,
                    IdArea = area.Id,
                    IdLocalidad = local.Id,
                    Codigo = fila.GetValue<string>("DNI Asesor"),
                    NombreCompleto = fila.GetValue<string>("Asesor"),
                    Dni = fila.GetValue<string>("DNI Asesor"),
                });
            }
            else
            {
                await _asesorRepository.ModificarAsync(new UpdateAsesorRequest
                {
                    Id = asesor.Id,
                    IdConcesionario = concesionario.Id,
                    IdLocalidad = local.Id,
                    IdArea = area.Id,
                    Codigo = fila.GetValue<string>("DNI Asesor"),
                    NombreCompleto = fila.GetValue<string>("Asesor"),
                    Dni = fila.GetValue<string>("DNI Asesor"),
                });
            }

            return await _asesorRepository.BuscarAsync(dniNombre)
                ?? throw new Exception("Asesor no encontrado.");
        }

        // ── Helpers de extracción de campos ──────────────────────────────────────
        private static string? ObtenerSerieOt(FilaExcel fila)
        {
            string? v = fila.GetValue<string>("Num.OT");
            if (string.IsNullOrEmpty(v)) v = fila.GetValue<string>("Serie");
            return v;
        }

        private static string? ObtenerConcesionario(FilaExcel fila)
        {
            string? cod = fila.GetValue<string>("Concesionario");
            return cod;
        }

        private static string? ObtenerCodigoLocal(FilaExcel fila)
        {
            int cod = fila.GetValue<int>("Código concesionario");
            if (cod == 0) cod = fila.GetValue<int>("Código");
            return cod == 0 ? "" : cod.ToString();
        }

        private static string? ObtenerDniNombreAsesor(FilaExcel fila)
        {
            string? v = fila.GetValue<string>("Asesor");
            if (string.IsNullOrEmpty(v)) v = fila.GetValue<string>("DNI Asesor");
            return v;
        }

        private static string? ObtenerFecha(FilaExcel fila)
        {
            string? v = fila.GetValue<string>("Fec.Apertura");
            if (string.IsNullOrEmpty(v)) v = fila.GetValue<string>("Fec. Ent. Real");
            return v;
        }

        private static DatosAtencionFila ExtraerDatosFila(FilaExcel fila) => new()
        {
            Cliente = fila.GetValue<string>("Nombre cliente cotizado")
                          .NullIfEmpty() ?? fila.GetValue<string>("Razón Social"),
            Telefono1 = fila.GetValue<string>("Telf. Fijo")
                          .NullIfEmpty() ?? fila.GetValue<string>("Teléfono"),
            Telefono2 = fila.GetValue<string>("Telf. Movil")
                          .NullIfEmpty() ?? fila.GetValue<string>("Tel.Cliente 2"),
            Contacto = fila.GetValue<string>("Contacto"),
            Placa = fila.GetValue<string>("Num.Placa"),
            Modelo = fila.GetValue<string>("Modelo"),
            AnioFab = fila.GetValue<string>("Año Fab."),
            Descripcion = fila.GetValue<string>("Descripción servicio"),
            TipoOt = fila.GetValue<int>("TipoOT") == 0 ? null : fila.GetValue<int>("TipoOT"),
            Odometro = fila.GetValue<int>("Odometro") == 0 ? null : (decimal?)fila.GetValue<int>("Odometro"),
        };

        // ── DTO interno ───────────────────────────────────────────────────────────
        private record DatosAtencionFila
        {
            public string? Cliente { get; init; }
            public string? Telefono1 { get; init; }
            public string? Telefono2 { get; init; }
            public string? Contacto { get; init; }
            public string? Placa { get; init; }
            public string? Modelo { get; init; }
            public string? AnioFab { get; init; }
            public string? Descripcion { get; init; }
            public int? TipoOt { get; init; }
            public decimal? Odometro { get; init; }
        }

        private DateTime? ConvertirFechaExcel(string? dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return null;

            dateString = dateString.Trim();
            string[] formats = new[]
            {
                "dd/MM/yyyy",
                "d/M/yyyy",
                "dd/MM/yy",
                "d/M/yy",
                "MM/dd/yyyy",
                "M/d/yyyy",
                "MM/dd/yy",
                "M/d/yy",
                "yyyy-MM-dd",
                "dd-MM-yyyy",
                "d-M-yyyy",
                "yyyy/MM/dd",
                "MM-dd-yyyy",
                "M-d-yyyy",
                "dd/MM/yyyy HH:mm:ss",
                "d/M/yyyy HH:mm:ss",
                "yyyy-MM-ddTHH:mm:ss"
            };

            DateTime date;

            if (DateTime.TryParseExact(dateString, formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date))
            {
                return date;
            }

            if (DateTime.TryParse(dateString, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out date))
            {
                return date;
            }

            Console.WriteLine($"No se pudo parsear la fecha: '{dateString}'. Usando fecha actual.");
            return null;
        }

        private void AddFooter(Document document)
        {
            var footer = new Paragraph($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(7)
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(150, 150, 150))
                .SetMarginTop(8);

            document.Add(footer);
        }

        private async Task AgregarEncabezadoAsync(Document document, KpiAsesorRequest request)
        {
            var headerDiv = new Div()
                .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(240, 248, 255))
                .SetPadding(12)
                .SetBorderRadius(new BorderRadius(8))
                .SetMarginBottom(8);
            Marca? brand = await _empresaRepository.BuscarMarcaAsync(request.IdMarca);
            var title = new Paragraph($"Reporte de Atributos: {brand?.Nombre}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(16)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(0, 71, 171))
                .SetMarginBottom(2);
            headerDiv.Add(title);
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            var subtitle = new Paragraph($"Proceso de {area?.Nombre}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(11)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(100, 100, 100))
                .SetMarginBottom(8);
            headerDiv.Add(subtitle);
            var titulo = "";
            var pretitulo = "";
            if (request.IdAsesor.HasValue)
            {
                pretitulo = "Asesor";
                Asesor? asesor = await _asesorRepository.BuscarAsync(request.IdAsesor.Value);
                if (asesor != null)
                {
                    titulo = $"{asesor.NombreCompleto}";
                }
            }
            else if (request.IdLocalidad.HasValue)
            {
                pretitulo = "Asesores";
                Localidad? local = await _empresaRepository.BuscarLocalAsync(request.IdLocalidad.Value);
                if (local != null)
                {
                    titulo = $"Todos los asesores de {local.IdConcesionarioNavigation.Nombre} - {local.Nombre}";
                }
            }
            else if (request.IdConcesionario.HasValue)
            {
                pretitulo = "Locales";
                Concesionario? dealership = await _empresaRepository.BuscarConcesionarioAsync(request.IdConcesionario.Value);
                if (dealership != null)
                {
                    titulo = $"Todos los locales de {dealership.Nombre}";
                }
            }
            else
            {
                pretitulo = "Locales";
                titulo = $"Todos los locales de todos los concesionarios";
            }
            var infoTable = new Table(new float[] { 1, 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(5);
            infoTable.AddCell(CreateCompactInfoCell(pretitulo, titulo));
            headerDiv.Add(infoTable);
            List<PeriodoResponse> periods = request.Periodos
                .Select(p => new PeriodoResponse()
                {
                    Anio = p.Anio,
                    Meses = p.Meses
                })
                .ToList();
            string periodlabel = "";
            string yearlabel = "";
            foreach (PeriodoResponse period in periods)
            {
                if (yearlabel == period.Anio.ToString())
                {
                    periodlabel += " - ";
                }
                periodlabel += $"{period.Etiqueta}";
                yearlabel = period.Anio.ToString();
            }
            if (periods[0].Meses?.Count < 12)
            {
                periodlabel += $" del {periods[0].Anio}";
            }
            var fecha = new Table(new float[] { 1, 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(5);
            fecha.AddCell(CreateCompactInfoCell("Periodos", periodlabel));
            headerDiv.Add(fecha);
            document.Add(headerDiv);
        }

        private async Task AgregarBarrasHorizontalesAsync(Document document, KpiConcesionarioRequest request)
        {
            var csBarData = await ObtenerListaBarraCsAsync(request);
            var npsBarData = await ObtenerListaBarraNpsAsync(request);
            var barsTable = new Table(new float[] { 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(6);
            var csCell = new Cell()
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(3);
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            string titleCS = "CS por Local";
            if (area?.Nombre == "Ventas")
            {
                titleCS = "SSI por Local";
            }
            else
            {
                titleCS = "CSI por Local";
            }
            if (csBarData?.Any() == true)
            {
                csCell.Add(CreateCompactBarSection(csBarData, titleCS, true, !request.IdLocalidad.HasValue));
            }
            barsTable.AddCell(csCell);
            var npsCell = new Cell()
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(3);

            if (npsBarData?.Any() == true)
            {
                npsCell.Add(CreateCompactBarSection(npsBarData, "NPS por Local", false, !request.IdLocalidad.HasValue));
            }
            barsTable.AddCell(npsCell);

            document.Add(barsTable);
        }

        private async Task AddHorizontalBarsAdviser(Document document, KpiAsesorRequest request)
        {
            var csBarData = await ObtenerListaBarraCsAsync(request);
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            var barsTable = new Table(new float[] { 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(6);
            var csCell = new Cell()
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(3);
            if (csBarData?.Any() == true)
            {
                csCell.Add(CreateCompactBarSection(csBarData, $"{(area?.Nombre == "Ventas" ? "SSI" : "CSI")} por {(request.IdLocalidad.HasValue ? "Asesor" : "Local")}", true, !request.IdAsesor.HasValue));
            }
            barsTable.AddCell(csCell);
            if (area?.Nombre == "Ventas")
            {
                var csDeliveryBarData = await ObtenerListaBarraCsEntregaAsync(request);
                var csDeliveryCell = new Cell()
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(3);
                if (csDeliveryBarData?.Any() == true)
                {
                    csDeliveryCell.Add(CreateCompactBarSection(csDeliveryBarData, $"{(area?.Nombre == "Ventas" ? "SSI" : "CSI")} por {(request.IdLocalidad.HasValue ? "Entrega" : "Local")}", true, !request.IdAsesor.HasValue));
                }
                barsTable.AddCell(csDeliveryCell);
            }
            document.Add(barsTable);
        }

        private async Task<List<BarraResponse>> ObtenerListaBarraCsEntregaAsync(KpiAsesorRequest request)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            if (request.IdAsesor.HasValue)
            {
                IEnumerable<KpiCsEntrega> lista = await _kpiRepository.ListarKpisCsEntregaAsync(request);
                var cultureEs = new CultureInfo("es-ES");
                foreach (PeriodoRequest periodo in request.Periodos)
                {
                    string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                    IEnumerable<KpiCsEntrega> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                            && kpi.Mes >= periodo.Meses.First()
                                                                            && kpi.Mes <= periodo.Meses.Last());
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = lista_periodo.Sum(kpi => kpi.Cantidad),
                        Etiqueta = etiqueta,
                        Valor = !lista_periodo.Any() || lista_periodo.Sum(kpi => kpi.Cantidad) <= 0
                            ? 0
                            : lista_periodo.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / lista_periodo.Sum(kpi => kpi.Cantidad) * 100
                    });
                }
            }
            else if (request.IdLocalidad.HasValue)
            {
                IEnumerable<Asesor> asesores = await _asesorRepository.ListarAsync(new ListAsesorRequest()
                {
                    IdArea = request.IdArea,
                    IdConcesionario = request.IdConcesionario,
                    IdLocalidad = request.IdLocalidad.Value
                });
                foreach (Asesor asesor in asesores)
                {
                    KpiAsesorRequest request1 = request;
                    request1.IdAsesor = asesor.Id;
                    IEnumerable<KpiCsEntrega> filas = await _kpiRepository.ListarKpisCsEntregaAsync(request1);
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = filas.Sum(f => f.Cantidad),
                        Etiqueta = $"{asesor.NombreCompleto}",
                        Valor = !filas.Any() || filas.Sum(f => f.Cantidad) <= 0
                                ? 0
                                : filas.Sum(f => f.Cantidad * f.CsCalculado) / filas.Sum(f => f.Cantidad) * 100
                    });
                }
            }
            else
            {
                IEnumerable<Localidad> locales = await _empresaRepository.ListarLocalidadesAsync(new ListLocalidadRequest()
                {
                    IdMarca = request.IdMarca,
                    IdEstudio = request.IdEstudio,
                    IdArea = request.IdArea,
                    IdConcesionario = request.IdConcesionario
                });
                foreach (Localidad local in locales)
                {
                    KpiAsesorRequest request2 = request;
                    request2.IdLocalidad = local.Id;
                    request2.IdConcesionario = local.IdConcesionario;
                    Concesionario? concesionario = await _empresaRepository.BuscarConcesionarioAsync(local.IdConcesionario);
                    if (concesionario == null)
                    {
                        throw new Exception("Concesionario no encontrado");
                    }
                    IEnumerable<KpiCsEntrega> filas = await _kpiRepository.ListarKpisCsEntregaAsync(request2);
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = filas.Sum(f => f.Cantidad),
                        Etiqueta = $"{concesionario.Nombre} {local.Nombre}",
                        Valor = !filas.Any() || filas.Sum(f => f.Cantidad) <= 0
                                ? 0
                                : filas.Sum(f => f.Cantidad * f.CsCalculado) / filas.Sum(f => f.Cantidad) * 100
                    });
                }
            }
            return respuesta;
        }

        private async Task<List<BarraResponse>> ObtenerListaBarraCsAsync(KpiConcesionarioRequest request)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            if (!request.IdLocalidad.HasValue)
            {
                IEnumerable<Localidad> locales = await _empresaRepository.ListarLocalidadesAsync(new ListLocalidadRequest()
                {
                    IdMarca = request.IdMarca,
                    IdEstudio = request.IdEstudio,
                    IdArea = request.IdArea,
                    IdConcesionario = request.IdConcesionario
                });
                foreach (Localidad local in locales)
                {
                    KpiConcesionarioRequest request_concesionario = new KpiConcesionarioRequest()
                    {
                        IdMarca = request.IdMarca,
                        IdEstudio = request.IdEstudio,
                        IdArea = request.IdArea,
                        Periodos = request.Periodos,
                        IdConcesionario = local.IdConcesionario,
                        IdLocalidad = local.Id
                    };
                    Concesionario? concesionario = await _empresaRepository.BuscarConcesionarioAsync(local.IdConcesionario);
                    if (concesionario == null)
                    {
                        throw new Exception("Concesionario no encontrado");
                    }
                    IEnumerable<KpiCsConcesionario> filas = await _kpiRepository.ListarKpisCsConcesionarioAsync(request_concesionario);
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = filas.Sum(f => f.Cantidad),
                        Etiqueta = $"{concesionario.Nombre} {local.Nombre}",
                        Valor = !filas.Any() || filas.Sum(f => f.Cantidad) <= 0
                                ? 0
                                : filas.Sum(f => f.Cantidad * f.CsCalculado) / filas.Sum(f => f.Cantidad) * 100
                    });
                }
            }
            else
            {
                var cultureEs = new CultureInfo("es-ES");
                IEnumerable<KpiCsConcesionario> lista = await _kpiRepository.ListarKpisCsConcesionarioAsync(request);
                foreach (PeriodoRequest periodo in request.Periodos)
                {
                    string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                    IEnumerable<KpiCsConcesionario> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                            && kpi.Mes >= periodo.Meses.First()
                                                                            && kpi.Mes <= periodo.Meses.Last());
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = lista_periodo.Sum(kpi => kpi.Cantidad),
                        Etiqueta = etiqueta,
                        Valor = !lista_periodo.Any() || lista_periodo.Sum(kpi => kpi.Cantidad) <= 0
                            ? 0
                            : lista_periodo.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / lista_periodo.Sum(kpi => kpi.Cantidad) * 100
                    });
                }
            }
            return respuesta;
        }

        private async Task<List<BarraResponse>> ObtenerListaBarraCsAsync(KpiAsesorRequest request)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            if (request.IdAsesor.HasValue)
            {
                IEnumerable<KpiCsAsesor> lista = await _kpiRepository.ListarKpisCsAsesorAsync(request);
                var cultureEs = new CultureInfo("es-ES");
                foreach (PeriodoRequest periodo in request.Periodos)
                {
                    string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                    IEnumerable<KpiCsAsesor> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                            && kpi.Mes >= periodo.Meses.First()
                                                                            && kpi.Mes <= periodo.Meses.Last());
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = lista_periodo.Sum(kpi => kpi.Cantidad),
                        Etiqueta = etiqueta,
                        Valor = !lista_periodo.Any() || lista_periodo.Sum(kpi => kpi.Cantidad) <= 0
                            ? 0
                            : lista_periodo.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / lista_periodo.Sum(kpi => kpi.Cantidad) * 100
                    });
                }
            }
            else if (request.IdLocalidad.HasValue)
            {
                IEnumerable<Asesor> asesores = await _asesorRepository.ListarAsync(new ListAsesorRequest()
                {
                    IdArea = request.IdArea,
                    IdConcesionario = request.IdConcesionario,
                    IdLocalidad = request.IdLocalidad.Value
                });
                foreach (Asesor asesor in asesores)
                {
                    KpiAsesorRequest request1 = new KpiAsesorRequest()
                    {
                        IdMarca = request.IdMarca,
                        IdEstudio = request.IdEstudio,
                        IdArea = request.IdArea,
                        IdConcesionario = request.IdConcesionario,
                        IdLocalidad = request.IdLocalidad,
                        Periodos = request.Periodos,
                        IdAsesor = asesor.Id
                    };
                    IEnumerable<KpiCsAsesor> filas = await _kpiRepository.ListarKpisCsAsesorAsync(request1);
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = filas.Sum(f => f.Cantidad),
                        Etiqueta = $"{asesor.NombreCompleto}",
                        Valor = !filas.Any() || filas.Sum(f => f.Cantidad) <= 0
                                ? 0
                                : filas.Sum(f => f.Cantidad * f.CsCalculado) / filas.Sum(f => f.Cantidad) * 100
                    });
                }
            }
            else
            {
                IEnumerable<Localidad> locales = await _empresaRepository.ListarLocalidadesAsync(new ListLocalidadRequest()
                {
                    IdMarca = request.IdMarca,
                    IdEstudio = request.IdEstudio,
                    IdArea = request.IdArea,
                    IdConcesionario = request.IdConcesionario
                });
                foreach (Localidad local in locales)
                {
                    KpiAsesorRequest request2 = new KpiAsesorRequest()
                    {
                        IdMarca = request.IdMarca,
                        IdEstudio = request.IdEstudio,
                        IdArea = request.IdArea,
                        Periodos = request.Periodos,
                        IdConcesionario = local.IdConcesionario,
                        IdLocalidad = local.Id
                    };
                    Concesionario? concesionario = await _empresaRepository.BuscarConcesionarioAsync(local.IdConcesionario);
                    if (concesionario == null)
                    {
                        throw new Exception("Concesionario no encontrado");
                    }
                    IEnumerable<KpiCsAsesor> filas = await _kpiRepository.ListarKpisCsAsesorAsync(request2);
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = filas.Sum(f => f.Cantidad),
                        Etiqueta = $"{concesionario.Nombre} {local.Nombre}",
                        Valor = !filas.Any() || filas.Sum(f => f.Cantidad) <= 0
                                ? 0
                                : filas.Sum(f => f.Cantidad * f.CsCalculado) / filas.Sum(f => f.Cantidad) * 100
                    });
                }
            }
            return respuesta;
        }

        private async Task<List<BarraResponse>> ObtenerListaBarraNpsAsync(KpiConcesionarioRequest request)
        {
            List<BarraResponse> respuesta = new List<BarraResponse>();
            if (!request.IdLocalidad.HasValue)
            {
                IEnumerable<Localidad> locales = await _empresaRepository.ListarLocalidadesAsync(new ListLocalidadRequest()
                {
                    IdMarca = request.IdMarca,
                    IdEstudio = request.IdEstudio,
                    IdArea = request.IdArea,
                    IdConcesionario = request.IdConcesionario
                });
                foreach (Localidad local in locales)
                {
                    KpiConcesionarioRequest request_concesionario = new KpiConcesionarioRequest()
                    {
                        IdMarca = request.IdMarca,
                        IdEstudio = request.IdEstudio,
                        IdArea = request.IdArea,
                        Periodos = request.Periodos,
                        IdConcesionario = local.IdConcesionario,
                        IdLocalidad = local.Id
                    };
                    Concesionario? concesionario = await _empresaRepository.BuscarConcesionarioAsync(local.IdConcesionario);
                    if (concesionario == null)
                    {
                        throw new Exception("Concesionario no encontrado");
                    }
                    IEnumerable<KpiNpsConcesionario> filas = await _kpiRepository.ListarKpisNpsConcesionarioAsync(request_concesionario);
                    int promotores = filas.Sum(kpi => kpi.CantidadPromotor) ?? 0;
                    int neutrales = filas.Sum(kpi => kpi.CantidadNeutral) ?? 0;
                    int detractores = filas.Sum(kpi => kpi.CantidadDetractor) ?? 0;
                    decimal npscalculado = 0;
                    if (promotores + neutrales + detractores > 0)
                    {
                        npscalculado = promotores - detractores < 0 ? 0 : (decimal)(promotores - detractores) / (promotores + neutrales + detractores);
                    }
                    respuesta.Add(new BarraResponse()
                    {
                        Cantidad = promotores + neutrales + detractores,
                        Etiqueta = $"{concesionario.Nombre} {local.Nombre}",
                        Valor = npscalculado * 100
                    });
                }
            }
            else
            {
                IEnumerable<KpiNpsConcesionario> lista = await _kpiRepository.ListarKpisNpsConcesionarioAsync(request);
                var cultureEs = new CultureInfo("es-ES");
                foreach (PeriodoRequest periodo in request.Periodos)
                {
                    string etiqueta = _etiquetaUtil.GenerarEtiqueta(periodo, cultureEs);
                    IEnumerable<KpiNpsConcesionario> lista_periodo = lista.Where(kpi => kpi.Anio == periodo.Anio
                                                                            && kpi.Mes >= periodo.Meses.First()
                                                                            && kpi.Mes <= periodo.Meses.Last());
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
                        Valor = npscalculado * 100
                    });
                }
            }
            return respuesta;
        }

        private async Task AgregarEncabezadoAsync(Document document, ListEncuestaRequest request)
        {
            // Contenedor principal del header con gradiente visual
            var headerDiv = new Div()
                .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(255, 243, 224))
                .SetPadding(12)
                .SetBorderRadius(new BorderRadius(8))
                .SetMarginBottom(8);
            Marca? brand = await _empresaRepository.BuscarMarcaAsync(request.IdMarca);
            var title = new Paragraph($"REPORTE DE Hot Alerts - {brand?.Nombre}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(16)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(230, 81, 0))
                .SetMarginBottom(2);
            headerDiv.Add(title);
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            var subtitle = new Paragraph($"Proceso de {area?.Nombre}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(11)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(100, 100, 100))
                .SetMarginBottom(8);
            headerDiv.Add(subtitle);
            var dealershipName = "Todos los concesionarios";
            if (request.IdConcesionario.HasValue)
            {
                var dealership = await _empresaRepository.BuscarConcesionarioAsync(request.IdConcesionario.Value);
                if (dealership != null)
                {
                    dealershipName = $"{dealership.Nombre} {dealership.Localidad}";
                }
            }
            var infoTable = new Table(new float[] { 1, 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(5);
            infoTable.AddCell(CreateCompactInfoCell("🏢 Concesionario", dealershipName));
            headerDiv.Add(infoTable);
            document.Add(headerDiv);
        }

        private async Task AgregarEncabezadoAsync(Document document, KpiConcesionarioRequest request)
        {
            var headerDiv = new Div()
                .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(240, 248, 255))
                .SetPadding(12)
                .SetBorderRadius(new BorderRadius(8))
                .SetMarginBottom(8);
            Marca? brand = await _empresaRepository.BuscarMarcaAsync(request.IdMarca);
            var title = new Paragraph($"Reporte de Resumen de KPI: {brand?.Nombre}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(16)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(0, 71, 171))
                .SetMarginBottom(2);
            headerDiv.Add(title);
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            var subtitle = new Paragraph($"Proceso de {area?.Nombre}")
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(11)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(100, 100, 100))
                .SetMarginBottom(8);
            headerDiv.Add(subtitle);
            var titulo = "";
            var pretitulo = "";
            if (request.IdLocalidad.HasValue)
            {
                pretitulo = "Local";
                Localidad? local = await _empresaRepository.BuscarLocalAsync(request.IdLocalidad.Value);
                if (local != null)
                {
                    titulo = $"{local.IdConcesionarioNavigation.Nombre} - {local.Nombre}";
                }
            }
            else if (request.IdConcesionario.HasValue)
            {
                pretitulo = "Locales";
                Concesionario? dealership = await _empresaRepository.BuscarConcesionarioAsync(request.IdConcesionario.Value);
                if (dealership != null)
                {
                    titulo = $"Todos los locales de {dealership.Nombre}";
                }
            }
            else
            {
                pretitulo = "Locales";
                titulo = $"Todos los locales de todos los concesionarios";
            }
            var infoTable = new Table(new float[] { 1, 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(5);
            infoTable.AddCell(CreateCompactInfoCell(pretitulo, titulo));
            headerDiv.Add(infoTable);
            List<PeriodoResponse> periods = request.Periodos
                .Select(p => new PeriodoResponse()
                {
                    Anio = p.Anio,
                    Meses = p.Meses
                })
                .ToList();
            string periodlabel = "";
            string yearlabel = "";
            foreach (PeriodoResponse period in periods)
            {
                if (yearlabel == period.Anio.ToString())
                {
                    periodlabel += " - ";
                }
                periodlabel += $"{period.Etiqueta}";
                yearlabel = period.Anio.ToString();
            }
            if (periods[0].Meses?.Count < 12)
            {
                periodlabel += $" del {periods[0].Anio}";
            }
            var fecha = new Table(new float[] { 1, 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(5);
            fecha.AddCell(CreateCompactInfoCell("Periodos", periodlabel));
            headerDiv.Add(fecha);
            document.Add(headerDiv);
        }

        private async Task AgregarGarficosIndicadorAsync(Document document, KpiConcesionarioRequest request)
        {
            IEnumerable<KpiCsConcesionario> kpis = await _kpiRepository.ListarKpisCsConcesionarioAsync(request);
            var csValue = kpis.Any() && kpis.Sum(kpi => kpi.Cantidad) > 0
                ? kpis.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / kpis.Sum(kpi => kpi.Cantidad) * 100
                : 0m;
            IEnumerable<KpiNpsConcesionario> kpisnps = await _kpiRepository.ListarKpisNpsConcesionarioAsync(request);
            var npsValue = CalcularNps(kpisnps);
            var gaugeTable = new Table(new float[] { 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(6)
                .SetMarginBottom(6);
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            string titleCS = "CS General";
            if (area?.Nombre == "Ventas")
            {
                titleCS = "SSI Calculado";
            }
            else
            {
                titleCS = "CSI Calculado";
            }
            var csCell = new Cell()
                .Add(CreateCompactGaugeCard(titleCS, csValue, true))
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(5);
            gaugeTable.AddCell(csCell);
            var npsCell = new Cell()
                .Add(CreateCompactGaugeCard("NPS General", npsValue, false))
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(5);
            gaugeTable.AddCell(npsCell);

            document.Add(gaugeTable);
        }

        private async Task AgregarGarficosIndicadorAsync(Document document, KpiAsesorRequest request)
        {
            IEnumerable<KpiCsAsesor> kpis = await _kpiRepository.ListarKpisCsAsesorAsync(request);
            var csValue = kpis.Any() && kpis.Sum(kpi => kpi.Cantidad) > 0
                ? kpis.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / kpis.Sum(kpi => kpi.Cantidad) * 100
                : 0m;
            Area? area = await _empresaRepository.BuscarAreaAsync(request.IdArea);
            var gaugeTable = new Table(new float[] { 1, 1 })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetMarginTop(6)
                .SetMarginBottom(6);
            var csCell = new Cell()
                .Add(CreateCompactGaugeCard($"{(area?.Nombre == "Ventas" ? "SSI" : "CSI")} Calculado Asesor", csValue, true))
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(5);
            gaugeTable.AddCell(csCell);

            if (area?.Nombre == "Ventas")
            {
                IEnumerable<KpiCsEntrega> kpis_delivery = await _kpiRepository.ListarKpisCsEntregaAsync(request);
                var csDeliveryValue = kpis_delivery.Any() && kpis_delivery.Sum(kpi => kpi.Cantidad) > 0
                    ? kpis_delivery.Sum(kpi => kpi.Cantidad * kpi.CsCalculado) / kpis_delivery.Sum(kpi => kpi.Cantidad) * 100
                    : 0m;
                var csDeliveryCell = new Cell()
                    .Add(CreateCompactGaugeCard($"{(area?.Nombre == "Ventas" ? "SSI" : "CSI")} Calculado Entrega", csDeliveryValue, true))
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(5);
                gaugeTable.AddCell(csDeliveryCell);
            }
            document.Add(gaugeTable);
        }

        private Cell CreateCompactInfoCell(string label, string value)
        {
            var cell = new Cell()
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(3)
                .SetTextAlignment(TextAlignment.CENTER);

            var combined = new Paragraph()
                .Add(new Text(label + "\n")
                    .SetFontSize(7)
                    .SetFontColor(new iText.Kernel.Colors.DeviceRgb(120, 120, 120)))
                .Add(new Text(value)
                    .SetFontSize(9)
                    .SetBold()
                    .SetFontColor(iText.Kernel.Colors.ColorConstants.BLACK));

            cell.Add(combined);
            return cell;
        }

        private Div CreateCompactGaugeCard(string title, decimal value, bool isCS)
        {
            var cardDiv = new Div()
                .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(252, 252, 252))
                .SetBorder(new iText.Layout.Borders.SolidBorder(new iText.Kernel.Colors.DeviceRgb(220, 220, 220), 1))
                .SetBorderRadius(new BorderRadius(8))
                .SetPadding(8)
                .SetTextAlignment(TextAlignment.CENTER);
            var titleColor = isCS ?
                new iText.Kernel.Colors.DeviceRgb(46, 125, 50) :
                new iText.Kernel.Colors.DeviceRgb(25, 118, 210);
            var titlePara = new Paragraph(title)
                .SetFontSize(10)
                .SetBold()
                .SetFontColor(titleColor)
                .SetMarginBottom(5);
            cardDiv.Add(titlePara);
            var gaugeImageBytes = GenerateCompactGaugeImage(value, isCS);
            var gaugeImage = new Image(iText.IO.Image.ImageDataFactory.Create(gaugeImageBytes))
                .SetWidth(140)
                .SetHeight(90)
                .SetHorizontalAlignment(HorizontalAlignment.CENTER);
            cardDiv.Add(gaugeImage);
            var valueColor = GetValueColor(value, isCS);
            var valueStatusDiv = new Div()
                .SetMarginTop(4);
            var valuePara = new Paragraph()
                .Add(new Text($"{value:F1}%")
                    .SetFontSize(18)
                    .SetBold()
                    .SetFontColor(valueColor))
                .SetTextAlignment(TextAlignment.CENTER)
                .SetMarginBottom(2);
            valueStatusDiv.Add(valuePara);
            cardDiv.Add(valueStatusDiv);

            return cardDiv;
        }

        private iText.Kernel.Colors.Color GetValueColor(decimal value, bool isCS)
        {
            if (isCS)
                return new iText.Kernel.Colors.DeviceRgb(46, 125, 50);
            else
                return new iText.Kernel.Colors.DeviceRgb(25, 118, 210);
        }

        private byte[] GenerateCompactGaugeImage(decimal value, bool isCS)
        {
            const int width = 300;
            const int height = 180;
            using var surface = SKSurface.Create(new SKImageInfo(width, height));
            var canvas = surface.Canvas;
            canvas.Clear(SKColors.Transparent);

            var centerX = width / 2;
            var centerY = height - 20;
            var radius = 85;
            var startAngle = 180;
            var sweepAngle = 180;
            var backgroundArcPaint = new SKPaint
            {
                Color = new SKColor(230, 230, 230),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 18,
                IsAntialias = true,
                StrokeCap = SKStrokeCap.Round
            };
            var rect = new SKRect(centerX - radius, centerY - radius, centerX + radius, centerY + radius);
            canvas.DrawArc(rect, startAngle, sweepAngle, false, backgroundArcPaint);
            var valueColor = GetGaugeColor(value, isCS);
            var valuePaint = new SKPaint
            {
                Shader = CreateGaugeGradient(centerX, centerY, radius, valueColor, isCS),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 18,
                IsAntialias = true,
                StrokeCap = SKStrokeCap.Round
            };
            var valueSweepAngle = (float)(value / 100 * sweepAngle);
            canvas.DrawArc(rect, startAngle, valueSweepAngle, false, valuePaint);
            var markerPaint = new SKPaint
            {
                Color = new SKColor(180, 180, 180),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1.5f,
                IsAntialias = true
            };

            var textPaint = new SKPaint
            {
                Color = new SKColor(120, 120, 120),
                TextSize = 9,
                IsAntialias = true,
                TextAlign = SKTextAlign.Center,
                Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Normal)
            };
            for (int i = 0; i <= 2; i++)
            {
                var angle = startAngle + (i * sweepAngle / 2);
                var rad = angle * Math.PI / 180;
                var innerX = centerX + (radius - 22) * (float)Math.Cos(rad);
                var innerY = centerY + (radius - 22) * (float)Math.Sin(rad);
                var outerX = centerX + (radius + 5) * (float)Math.Cos(rad);
                var outerY = centerY + (radius + 5) * (float)Math.Sin(rad);
                canvas.DrawLine(innerX, innerY, outerX, outerY, markerPaint);
                var labelX = centerX + (radius - 35) * (float)Math.Cos(rad);
                var labelY = centerY + (radius - 35) * (float)Math.Sin(rad) + 3;
                canvas.DrawText($"{i * 50}", labelX, labelY, textPaint);
            }
            var pointerAngle = startAngle + valueSweepAngle;
            var pointerRad = pointerAngle * Math.PI / 180;
            var shadowPaint = new SKPaint
            {
                Color = new SKColor(0, 0, 0, 40),
                Style = SKPaintStyle.Fill,
                IsAntialias = true,
                MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3)
            };
            var pointerX = centerX + (radius - 10) * (float)Math.Cos(pointerRad);
            var pointerY = centerY + (radius - 10) * (float)Math.Sin(pointerRad);
            canvas.DrawCircle(pointerX + 1, pointerY + 1, 6, shadowPaint);
            var pointerPaint = new SKPaint
            {
                Color = valueColor,
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };
            canvas.DrawCircle(pointerX, pointerY, 5, pointerPaint);
            var pointerBorderPaint = new SKPaint
            {
                Color = SKColors.White,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 2,
                IsAntialias = true
            };
            canvas.DrawCircle(pointerX, pointerY, 5, pointerBorderPaint);
            return ConvertSurfaceToBytes(surface);
        }

        private byte[] ConvertSurfaceToBytes(SKSurface surface)
        {
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        private SKColor GetGaugeColor(decimal value, bool isCS)
        {
            if (isCS)
            {
                return new SKColor(76, 175, 80);
            }
            else
            {
                return new SKColor(33, 150, 243);
            }
        }

        private SKShader CreateGaugeGradient(float centerX, float centerY, float radius, SKColor baseColor, bool isCS)
        {
            var lightColor = baseColor.WithAlpha(200);
            return SKShader.CreateRadialGradient(
                new SKPoint(centerX, centerY - radius / 2),
                radius,
                new SKColor[] { lightColor, baseColor },
                new float[] { 0.3f, 1.0f },
                SKShaderTileMode.Clamp);
        }

        private Div CreateCompactBarSection(List<BarraResponse> data, string title, bool isCS, bool ordenar = false)
        {
            var sectionDiv = new Div()
                .SetBorder(new iText.Layout.Borders.SolidBorder(new iText.Kernel.Colors.DeviceRgb(220, 220, 220), 1))
                .SetBorderRadius(new BorderRadius(6))
                .SetPadding(6)
                .SetBackgroundColor(iText.Kernel.Colors.ColorConstants.WHITE);
            var titleBgColor = isCS ?
                new iText.Kernel.Colors.DeviceRgb(232, 245, 233) :
                new iText.Kernel.Colors.DeviceRgb(227, 242, 253);
            var titleDiv = new Div()
                .SetBackgroundColor(titleBgColor)
                .SetPadding(4)
                .SetBorderRadius(new BorderRadius(4))
                .SetMarginBottom(5);
            var titlePara = new Paragraph(title)
                .SetFontSize(9)
                .SetBold()
                .SetFontColor(iText.Kernel.Colors.ColorConstants.BLACK);
            titleDiv.Add(titlePara);
            sectionDiv.Add(titleDiv);
            List<BarraResponse> sortedData = data;
            if (ordenar)
            {
                sortedData = data.OrderBy(d => d.Etiqueta).ToList();
            }
            foreach (var item in sortedData)
            {
                var label = item.Etiqueta ?? "N/A";
                var value = item.Valor ?? 0;
                var barContainer = new Div()
                    .SetMarginBottom(3);
                var infoTable = new Table(new float[] { 2, 1 })
                    .SetWidth(UnitValue.CreatePercentValue(100))
                    .SetMarginBottom(1);
                var labelPara = new Paragraph(TruncateLabel(label, 20))
                    .SetFontSize(7)
                    .SetMargin(0);
                var valuePara = new Paragraph($"{value:F1}%")
                    .SetFontSize(7)
                    .SetBold()
                    .SetFontColor(GetValueColor(value, isCS))
                    .SetMargin(0)
                    .SetTextAlignment(TextAlignment.RIGHT);
                infoTable.AddCell(new Cell()
                    .Add(labelPara)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(0));
                infoTable.AddCell(new Cell()
                    .Add(valuePara)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(0));
                barContainer.Add(infoTable);
                var barBackDiv = new Div()
                    .SetHeight(8)
                    .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(240, 240, 240))
                    .SetBorderRadius(new BorderRadius(4));
                var fillWidth = Math.Min(100, Math.Max(0, value));
                var fillColor = GetBarColor(value, isCS);
                var fillDiv = new Div()
                    .SetHeight(8)
                    .SetWidth(UnitValue.CreatePercentValue((float)fillWidth))
                    .SetBackgroundColor(fillColor)
                    .SetBorderRadius(new BorderRadius(4));
                barBackDiv.Add(fillDiv);
                barContainer.Add(barBackDiv);
                sectionDiv.Add(barContainer);
            }
            return sectionDiv;
        }

        private string TruncateLabel(string label, int maxLength)
        {
            if (string.IsNullOrEmpty(label) || label.Length <= maxLength)
                return label;

            return label.Substring(0, maxLength - 3) + "...";
        }

        private iText.Kernel.Colors.Color GetBarColor(decimal value, bool isCS)
        {
            var skColor = GetGaugeColor(value, isCS);
            return new iText.Kernel.Colors.DeviceRgb(skColor.Red, skColor.Green, skColor.Blue);
        }

        private void AgregarGraficoBarraApilada(Document document, List<BarraApiladaResponse> stackedData)
        {
            if (stackedData == null || !stackedData.Any())
            {
                return;
            }
            var chartDiv = new Div()
                .SetBorder(new iText.Layout.Borders.SolidBorder(new iText.Kernel.Colors.DeviceRgb(220, 220, 220), 1))
                .SetBorderRadius(new BorderRadius(6))
                .SetPadding(8)
                .SetBackgroundColor(iText.Kernel.Colors.ColorConstants.WHITE)
                .SetMarginTop(8)
                .SetMarginBottom(8);
            var titleDiv = new Div()
                .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(255, 243, 224))
                .SetPadding(5)
                .SetBorderRadius(new BorderRadius(4))
                .SetMarginBottom(8);
            var titlePara = new Paragraph("Distribución de Hot Alerts")
                .SetFontSize(10)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(230, 81, 0));
            titleDiv.Add(titlePara);
            chartDiv.Add(titleDiv);
            foreach (var item in stackedData)
            {
                var label = item.Etiqueta ?? "N/A";
                var stackedBars = item.BarraPilas ?? new List<PilaResponse>();
                if (!stackedBars.Any()) continue;
                var total = stackedBars.Sum(s => s.Valor);
                if (total == 0) continue;
                var barContainer = new Div()
                    .SetMarginBottom(5);
                var infoTable = new Table(new float[] { 2, 1 })
                    .SetWidth(UnitValue.CreatePercentValue(100))
                    .SetMarginBottom(2);
                var labelPara = new Paragraph(TruncateLabel(label, 25))
                    .SetFontSize(8)
                    .SetMargin(0);
                var totalPara = new Paragraph($"Total: {total:F0}")
                    .SetFontSize(8)
                    .SetBold()
                    .SetMargin(0)
                    .SetTextAlignment(TextAlignment.RIGHT);
                infoTable.AddCell(new Cell()
                    .Add(labelPara)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(0));
                infoTable.AddCell(new Cell()
                    .Add(totalPara)
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                    .SetPadding(0));
                barContainer.Add(infoTable);
                var proportions = stackedBars.Select(s => (float)Math.Max(s.Valor / total, 0.001m)).ToArray();
                var stackedBarTable = new Table(proportions)
                    .SetWidth(UnitValue.CreatePercentValue(100))
                    .SetBorder(iText.Layout.Borders.Border.NO_BORDER);
                foreach (var segment in stackedBars)
                {
                    var segmentValue = segment.Valor;
                    var segmentLabel = segment.Etiqueta ?? "";
                    var segmentColor = GetStackedBarColor(segmentLabel);
                    var segmentCell = new Cell()
                        .SetBackgroundColor(segmentColor)
                        .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                        .SetVerticalAlignment(VerticalAlignment.MIDDLE)
                        .SetTextAlignment(TextAlignment.CENTER)
                        .SetHeight(14)
                        .SetPadding(2);
                    if (segmentValue / total >= 0.10m)
                    {
                        segmentCell.Add(new Paragraph($"{segmentValue:F0}")
                            .SetFontSize(7)
                            .SetBold()
                            .SetFontColor(iText.Kernel.Colors.ColorConstants.WHITE)
                            .SetMargin(0));
                    }
                    stackedBarTable.AddCell(segmentCell);
                }
                barContainer.Add(stackedBarTable);
                var legendColumnCount = Math.Min(stackedBars.Count, 4);
                var legendWidths = Enumerable.Repeat(1f, legendColumnCount).ToArray();
                var legendTable = new Table(legendWidths)
                    .SetWidth(UnitValue.CreatePercentValue(100))
                    .SetMarginTop(1);
                foreach (var segment in stackedBars)
                {
                    var segmentLabel = segment.Etiqueta ?? "N/A";
                    var segmentValue = segment.Valor;
                    var segmentColor = GetStackedBarColor(segmentLabel);
                    legendTable.AddCell(CreateLegendCell(segmentLabel, (int)segmentValue, segmentColor));
                }
                barContainer.Add(legendTable);
                chartDiv.Add(barContainer);
            }
            document.Add(chartDiv);
        }

        private Cell CreateLegendCell(string label, int value, iText.Kernel.Colors.Color color)
        {
            var cell = new Cell()
                .SetBorder(iText.Layout.Borders.Border.NO_BORDER)
                .SetPadding(1)
                .SetTextAlignment(TextAlignment.CENTER);
            var legendPara = new Paragraph()
                .Add(new Text("■ ")
                    .SetFontColor(color)
                    .SetFontSize(8))
                .Add(new Text($"{label}: {value}")
                    .SetFontSize(6)
                    .SetFontColor(new iText.Kernel.Colors.DeviceRgb(100, 100, 100)))
                .SetMargin(0);
            cell.Add(legendPara);
            return cell;
        }

        private iText.Kernel.Colors.Color GetStackedBarColor(string label)
        {
            var lowerLabel = label?.ToLower() ?? "";
            if (lowerLabel.Contains("detractor") || lowerLabel.Contains("detractores"))
                return new iText.Kernel.Colors.DeviceRgb(255, 99, 132);
            if (lowerLabel.Contains("neutral") || lowerLabel.Contains("neutrales"))
                return new iText.Kernel.Colors.DeviceRgb(255, 206, 86);
            var colors = new[]
            {
                new iText.Kernel.Colors.DeviceRgb(33, 150, 243),
                new iText.Kernel.Colors.DeviceRgb(156, 39, 176),
                new iText.Kernel.Colors.DeviceRgb(0, 150, 136), 
                new iText.Kernel.Colors.DeviceRgb(255, 193, 7),
                new iText.Kernel.Colors.DeviceRgb(121, 85, 72), 
            };
            var hash = Math.Abs(label?.GetHashCode() ?? 0);
            return colors[hash % colors.Length];
        }

        private async Task AgregarTablaAsync(Document document, IEnumerable<Encuesta> encuestas)
        {
            if (encuestas == null || !encuestas.Any())
            {
                var noDataPara = new Paragraph("No se encontraron Hot Alerts para el período seleccionado.")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFontSize(10)
                    .SetFontColor(new iText.Kernel.Colors.DeviceRgb(150, 150, 150))
                    .SetMarginTop(10);
                document.Add(noDataPara);
                return;
            }
            var tableTitle = new Paragraph("Detalle de Hot Alerts")
                .SetFontSize(11)
                .SetBold()
                .SetFontColor(new iText.Kernel.Colors.DeviceRgb(230, 81, 0))
                .SetMarginTop(10)
                .SetMarginBottom(5);
            document.Add(tableTitle);
            var sortedSurveys = encuestas.OrderByDescending(s => s.Id).ToList();
            var table = new Table(new float[] { 1f, 1f, 1.5f, 1f, 0.8f, 2f, 1.5f })
                .SetWidth(UnitValue.CreatePercentValue(100))
                .SetFontSize(7);
            table.AddHeaderCell(CreateTableHeaderCell("Fecha"));
            table.AddHeaderCell(CreateTableHeaderCell("Concesionario"));
            table.AddHeaderCell(CreateTableHeaderCell("Cliente"));
            table.AddHeaderCell(CreateTableHeaderCell("Asesor"));
            table.AddHeaderCell(CreateTableHeaderCell("Nota"));
            table.AddHeaderCell(CreateTableHeaderCell("Voz del Cliente"));
            table.AddHeaderCell(CreateTableHeaderCell("Justificación"));
            var detractorsCount = 0;
            var neutralsCount = 0;
            foreach (var encuesta in sortedSurveys)
            {
                HotAlert? alerta = await _encuestaRepository.BuscarHotAlertAsync(encuesta.Id);
                table.AddCell(CreateTableDataCell((encuesta.IdAtencionNavigation.FechaApertura ?? encuesta.IdAtencionNavigation.FechaEntrega ?? DateTime.UtcNow).ToString("dd/MM/yyyy") ?? "N/A"));
                table.AddCell(CreateTableDataCell($"{encuesta.IdAtencionNavigation.IdConcesionarioNavigation?.Nombre} {encuesta.IdAtencionNavigation.IdConcesionarioNavigation?.Localidad}" ?? "N/A"));
                var customerText = $"{encuesta.IdAtencionNavigation.Cliente ?? "N/A"}\n{encuesta.IdAtencionNavigation.Placa ?? ""}";
                table.AddCell(CreateTableDataCell(customerText));
                table.AddCell(CreateTableDataCell(encuesta.IdAtencionNavigation.IdAsesorNavigation?.NombreCompleto ?? "N/A"));
                var noteCell = new Cell()
                    .SetPadding(3)
                    .SetVerticalAlignment(VerticalAlignment.MIDDLE)
                    .SetTextAlignment(TextAlignment.CENTER);
                var noteColor = alerta?.Nota <= 6
                    ? new iText.Kernel.Colors.DeviceRgb(244, 67, 54)
                    : new iText.Kernel.Colors.DeviceRgb(255, 152, 0);
                var notePara = new Paragraph($"{alerta?.Nota:F1}")
                    .SetFontSize(8)
                    .SetBold()
                    .SetFontColor(noteColor)
                    .SetMargin(0);
                noteCell.Add(notePara);
                table.AddCell(noteCell);
                var voiceText = !string.IsNullOrEmpty(alerta?.Mensaje)
                    ? TruncateLabel(alerta.Mensaje, 100)
                    : "Sin comentarios";
                table.AddCell(CreateTableDataCell(voiceText));
                var justificationText = !string.IsNullOrEmpty(alerta?.Justificacion)
                    ? TruncateLabel(alerta.Justificacion, 80)
                    : "Sin justificación";
                table.AddCell(CreateTableDataCell(justificationText));
                if(alerta?.Nota <= 6)
                {
                    detractorsCount++;
                }
                else
                {
                    neutralsCount++;
                }
            }
            document.Add(table);
            var summaryDiv = new Div()
                .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(245, 245, 245))
                .SetPadding(6)
                .SetBorderRadius(new BorderRadius(4))
                .SetMarginTop(8);
            var summaryPara = new Paragraph()
                .Add(new Text("Resumen: ")
                    .SetFontSize(8)
                    .SetBold())
                .Add(new Text($"Total de alertas: {encuestas.Count()} | ")
                    .SetFontSize(7))
                .Add(new Text($"Detractores: {detractorsCount} | ")
                    .SetFontSize(7)
                    .SetFontColor(new iText.Kernel.Colors.DeviceRgb(244, 67, 54)))
                .Add(new Text($"Neutrales: {neutralsCount}")
                    .SetFontSize(7)
                    .SetFontColor(new iText.Kernel.Colors.DeviceRgb(255, 152, 0)));
            summaryDiv.Add(summaryPara);
            document.Add(summaryDiv);
        }

        private Cell CreateTableDataCell(string text)
        {
            return new Cell()
                .Add(new Paragraph(text ?? "N/A")
                    .SetFontSize(6)
                    .SetMargin(0))
                .SetPadding(3)
                .SetVerticalAlignment(VerticalAlignment.MIDDLE);
        }

        private Cell CreateTableHeaderCell(string text)
        {
            return new Cell()
                .Add(new Paragraph(text)
                    .SetFontSize(7)
                    .SetBold()
                    .SetFontColor(iText.Kernel.Colors.ColorConstants.WHITE)
                    .SetMargin(0))
                .SetBackgroundColor(new iText.Kernel.Colors.DeviceRgb(230, 81, 0))
                .SetPadding(4)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetVerticalAlignment(VerticalAlignment.MIDDLE);
        }

        private decimal CalcularNps(IEnumerable<KpiNpsConcesionario> lista)
        {
            int promotores = lista.Sum(kpi => kpi.CantidadPromotor) ?? 0;
            int neutrales = lista.Sum(kpi => kpi.CantidadNeutral) ?? 0;
            int detractores = lista.Sum(kpi => kpi.CantidadDetractor) ?? 0;
            int total = promotores + neutrales + detractores;
            if (total == 0) return 0m;
            decimal nps = (decimal)(promotores - detractores) / total * 100;
            return nps < 0 ? 0m : Math.Round(nps, 1);
        }

        #endregion
    }

    public static class StringExtensions
    {
        public static string? NullIfEmpty(this string? s) =>
            string.IsNullOrEmpty(s) ? null : s;
    }
}
