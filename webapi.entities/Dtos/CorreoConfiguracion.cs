using System.Text.Json.Serialization;

namespace webapi.entities.Dtos
{
    public class CorreoConfiguracion
    {
        [JsonPropertyName("idCliente")]
        public string IdCliente { get; set; } = string.Empty;

        [JsonPropertyName("idEmpresa")]
        public string IdEmpresa { get; set; } = string.Empty;

        [JsonPropertyName("clienteSecreto")]
        public string ClienteSecreto { get; set; } = string.Empty;

        [JsonPropertyName("correoUsuario")]
        public string CorreoUsuario { get; set; } = string.Empty;

        [JsonPropertyName("alcances")]
        public string[] Alcances { get; set; } = new[] {
            "https://graph.microsoft.com/.default"
        };
    }
}
