using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class RespuestaResponse(Respuesta respuesta)
    {
        private readonly Respuesta _respuesta = respuesta;

        public int Id => _respuesta.Id;

        public int IdEncuesta => _respuesta.IdEncuesta;

        public int IdPregunta => _respuesta.IdPregunta;

        public int? IdIndicador => _respuesta.IdIndicador;

        public string TipoRespuesta => _respuesta.TipoRespuesta;

        public string? RespuestaTexto => _respuesta.RespuestaTexto;

        public string? TipoCliente => _respuesta.TipoCliente;

        public bool EsNps => _respuesta.EsNps;
    }
}
