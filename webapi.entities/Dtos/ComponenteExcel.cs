using System.Text.Json;

namespace webapi.entities.Dtos
{
    public class ComponenteExcel
    {
        public string? Columna { get; set; }

        public JsonElement? Valor { get; set; }

        public string? TipoDato { get; set; }

        public string? ValorString => Valor?.ValueKind == JsonValueKind.Null
            ? null
            : Valor?.ToString();
    }
}
