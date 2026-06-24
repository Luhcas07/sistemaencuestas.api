namespace webapi.entities.Dtos.Requests.Usuario
{
    public class VerificarCodigoRequest
    {
        public string SessionId { get; set; } = string.Empty;

        public string Codigo { get; set; } = string.Empty;
    }
}
