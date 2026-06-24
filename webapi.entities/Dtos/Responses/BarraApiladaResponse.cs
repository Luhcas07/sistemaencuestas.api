namespace webapi.entities.Dtos.Responses
{
    public class BarraApiladaResponse
    {
        public string? Etiqueta { get; set; }

        public List<PilaResponse>? BarraPilas { get; set; }
    }
}
