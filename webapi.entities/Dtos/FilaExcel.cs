using System.Globalization;
using System.Text;
using System.Text.Json;

namespace webapi.entities.Dtos
{
    public class FilaExcel
    {
        public int NumeroFila { get; set; }

        public List<ComponenteExcel> Columnas { get; set; } = new();

        public object? GetValue(string columnName)
        {
            var componente = Columnas.FirstOrDefault(c =>
                c.Columna?.Equals(columnName.Trim(), StringComparison.OrdinalIgnoreCase) == true
            );
            if (componente?.Valor == null) return null;
            if (componente.Valor is JsonElement element)
            {
                return element.ValueKind switch
                {
                    JsonValueKind.String => element.GetString(),
                    JsonValueKind.Number => element.TryGetInt64(out var l)
                                             ? (object)l
                                             : element.GetDouble(),
                    JsonValueKind.True => (object)true,
                    JsonValueKind.False => (object)false,
                    JsonValueKind.Null => null,
                    _ => element.ToString()
                };
            }
            return componente.Valor;
        }

        public T? GetValue<T>(string columnName)
        {
            columnName = RemoveDiacritics(columnName);
            columnName = columnName
               .Replace(" ", "_")
               .Replace("-", "_")
               .Replace(".", "_")
               .Replace("(", "")
               .Replace(")", "")
               .Replace("/", "_")
               .Replace("\\", "_")
               .ToLowerInvariant();
            object? value = GetValue(columnName);
            if (value == null || value == DBNull.Value)
                return default;
            string stringValue = value.ToString() ?? string.Empty;
            if (typeof(T) == typeof(string))
            {
                return (T)(object)stringValue;
            }
            try
            {
                Type targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
                if (string.IsNullOrWhiteSpace(stringValue))
                    return default;
                var converter = System.ComponentModel.TypeDescriptor.GetConverter(targetType);
                if (converter != null && converter.CanConvertFrom(typeof(string)))
                {
                    return (T)converter.ConvertFromString(null, CultureInfo.InvariantCulture, stringValue);
                }
                return (T)Convert.ChangeType(stringValue, targetType, CultureInfo.InvariantCulture);
            }
            catch
            {
                return default;
            }
        }

        private static string RemoveDiacritics(string text)
        {
            string? normalizedString = text.Normalize(NormalizationForm.FormD);
            StringBuilder? stringBuilder = new StringBuilder();
            foreach (char c in normalizedString)
            {
                UnicodeCategory unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }
            return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
