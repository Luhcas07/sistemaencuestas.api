namespace webapi.entities.Dtos.Requests.Encuesta
{
    public class UpdateEncuestaRequest
    {
        public int Id { get; set; }

        public string? Observacion { get; set; }

        public int CantidadLlamada { get; set; }

        public int? IdEstadoAtencion { get; set; }

        public List<AddRespuestaRequest> Respuestas { get; set; } = new List<AddRespuestaRequest>();
    }
}
