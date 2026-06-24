using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class CuestionarioResponse(Cuestionario cuestionario)
    {
        private readonly Cuestionario _cuestionario = cuestionario;

        public int Id => _cuestionario.Id;

        public Guid IdMarca => _cuestionario.IdMarca;

        public Guid IdEstudio => _cuestionario.IdEstudio;

        public Guid IdArea => _cuestionario.IdArea;

        public DateTime FechaUsoInicio => _cuestionario.FechaUsoInicio;

        public DateTime? FechaUsoFin => _cuestionario.FechaUsoFin;

        public bool Estado => _cuestionario.Estado;

        public List<PreguntaResponse> Preguntas { get; set; } = new List<PreguntaResponse>();
    }
}
