namespace webapi.entities.Dtos.Requests.Encuesta
{
    public class AddRespuestaRequest
    {
        public int IdPregunta { get; set; }

        public int? IdIndicador { get; set; }

        public string TipoRespuesta { get; set; } = null!;

        public string? RespuestaTexto { get; set; }

        public string? TipoCliente { get; set; }

        public bool EsNps { get; set; }
    }
}
