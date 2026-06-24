using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class PreguntaResponse(Pregunta pregunta)
    {
        private readonly Pregunta _pregunta = pregunta;

        public int Id => _pregunta.Id;

        public int IdCuestionario => _pregunta.IdCuestionario;

        public string IdTipoPregunta => _pregunta.IdTipoPregunta;

        public int? IdIndicador => _pregunta.IdIndicador;

        public string Numero => _pregunta.Numero;

        public string Texto => _pregunta.Texto;

        public bool Obligatorio => _pregunta.Obligatorio;

        public bool Estado => _pregunta.Estado;

        public CondicionPreguntaResponse? Condicion { get; set; }
    }
}
