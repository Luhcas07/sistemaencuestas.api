using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class HotAlertResponse(HotAlert alerta)
    {
        private readonly HotAlert _alerta = alerta;

        public int Id => _alerta.Id;

        public int IdRespuesta => _alerta.IdRespuesta;

        public int Nota => _alerta.Nota;

        public string Mensaje => _alerta.Mensaje;

        public string? Justificacion => _alerta.Justificacion;
    }
}
