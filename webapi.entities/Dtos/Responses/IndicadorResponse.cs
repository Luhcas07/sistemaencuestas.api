using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class IndicadorResponse(Indicador indicador)
    {
        private readonly Indicador _indicador = indicador;

        public string? Nombre => _indicador.Nombre;

        public decimal? Valor { get; set; }

        public int Cantidad { get; set; }
    }
}
