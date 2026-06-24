namespace webapi.entities.Dtos.Responses
{
    public class PreAutorizacionResponse
    {
        public string SessionId { get; set; } = string.Empty;
        
        public string Mensaje { get; set; } = "Código enviado al correo registrado.";
        
        public string CorreoOculto { get; set; } = string.Empty;
    }
}
