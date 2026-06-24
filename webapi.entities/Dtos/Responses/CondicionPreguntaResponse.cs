using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class CondicionPreguntaResponse(CondicionPregunta condicion)
    {
        private readonly CondicionPregunta _condicion = condicion;

        public int Id => _condicion.Id;

        public int IdPregunta => _condicion.IdPregunta;

        public int IdPreguntaRef => _condicion.IdPreguntaRef;

        public string Operador => _condicion.Operador;

        public int? ValorMin => _condicion.ValorMin;

        public int? ValorMax => _condicion.ValorMax;

        public string? ValorIgual => _condicion.ValorIgual;
    }
}
