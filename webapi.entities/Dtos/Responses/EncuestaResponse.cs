using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class EncuestaResponse(Encuesta encuesta)
    {
        private readonly Encuesta _encuesta = encuesta;

        public int Id => _encuesta.Id;

        public int IdAtencion => _encuesta.IdAtencion;

        public Guid? RealizadoPor => _encuesta.RealizadoPor;

        public DateTime RealizadoEn => _encuesta.RealizadoEn;

        public string? Observacion => _encuesta.Observacion;

        public int CantidadLlamada => _encuesta.CantidadLlamada;

        public int? IdHotAlert => _encuesta.IdHotAlert;

        public decimal? CsAsesor => _encuesta.CsAsesor;

        public decimal? CsEntregar => _encuesta.CsEntregar;

        public decimal? CsGeneral => _encuesta.CsGeneral;

        public string Estado { get; set; } = "Pendiente";

        public HotAlertResponse? Alerta { get; set; }

        public AtencionResponse Atencion => new AtencionResponse(_encuesta.IdAtencionNavigation);

        public List<RespuestaResponse> Respuestas { get; set; } = new List<RespuestaResponse>();
    }
}
