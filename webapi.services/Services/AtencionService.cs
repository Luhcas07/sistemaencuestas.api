using webapi.entities.Dtos.Requests.Atencion;
using webapi.entities.Dtos.Requests.Empresa;
using webapi.entities.Dtos.Responses;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.services.Interfaces;

namespace webapi.services.Services
{
    public class AtencionService(IAtencionRepository atencionRepository, IEmpresaRepository empresaRepository, IEncuestaRepository encuestaRepository) : IAtencionService
    {
        private readonly IAtencionRepository _atencionRepository = atencionRepository;

        private readonly IEmpresaRepository _empresaRepository = empresaRepository;

        private readonly IEncuestaRepository _encuestaRepository = encuestaRepository;

        public async Task<CuestionarioResponse?> BuscarCuestionarioAsync(ListCuestionarioRequest request)
        {
            Cuestionario? cuestionario = await _empresaRepository.BuscarCuestionarioAsync(request);
            return cuestionario == null ? null : new CuestionarioResponse(cuestionario);

        }

        public async Task<ListResponse<AtencionResponse>> ListarAsync(ListAtencionRequest request)
        {
            try
            {
                int total = 0;
                IEnumerable<Atencion> listacompleta = await _atencionRepository.ListarAsync(request);
                total = listacompleta.Count();
                IEnumerable<Atencion> listarespuesta = listacompleta.Skip((request.Pagina - 1) * request.TamanioPagina).Take(request.TamanioPagina);
                List<AtencionResponse> atenciones = new List<AtencionResponse>();
                foreach (Atencion atencion in listarespuesta)
                {
                    AtencionResponse objeto = new AtencionResponse(atencion);
                    if(atencion.Encuesta != null)
                    {
                        Encuesta? encuesta = await _encuestaRepository.BuscarAsync(atencion.Encuesta.Id);
                        if(encuesta != null)
                        {
                            objeto.Encuesta = new EncuestaResponse(encuesta);
                        }
                    }
                    atenciones.Add(objeto);
                }
                return new ListResponse<AtencionResponse>()
                {
                    Lista = atenciones,
                    Pagina = request.Pagina,
                    Total = total,
                };
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public async Task<List<PreguntaResponse>> ListarPreguntasAsync(int id)
        {
            List<PreguntaResponse> respuesta = new List<PreguntaResponse>();
            IEnumerable<Pregunta> preguntas = await _empresaRepository.ListarPreguntasAsync(id);
            foreach (Pregunta pregunta in preguntas)
            {
                CondicionPregunta? condicion = await _empresaRepository.BuscarCondicionAsync(pregunta.Id);
                PreguntaResponse pregunta_response = new PreguntaResponse(pregunta)
                {
                    Condicion = condicion == null ? null : new CondicionPreguntaResponse(condicion)
                };
                respuesta.Add(pregunta_response);
            }
            return respuesta;
        }
    }
}
