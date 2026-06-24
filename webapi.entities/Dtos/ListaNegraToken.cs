namespace webapi.entities.Dtos
{
    public class ListaNegraToken
    {
        public string Token { get; set; } = string.Empty;

        public DateTime FechaExpiracion { get; set; }

        public DateTime FechaCreacion { get; set; }
    }
}
