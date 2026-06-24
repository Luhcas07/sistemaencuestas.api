namespace webapi.entities.Dtos.Requests.Usuario
{
    public class CambiarContraseniaRequest
    {
        public Guid IdUsuario { get; set; }

        public string? ContraseniaActual { get; set; }

        public string? ContraseniaNueva { get; set; }
    }
}
