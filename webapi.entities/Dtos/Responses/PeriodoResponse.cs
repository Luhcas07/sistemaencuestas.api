using System.Globalization;

namespace webapi.entities.Dtos.Responses
{
    public class PeriodoResponse
    {
        public List<int>? Meses { get; set; }

        public int Anio { get; set; }

        private static readonly CultureInfo cultureEs = new CultureInfo("es-ES");

        public string Etiqueta
        {
            get
            {
                if (Meses == null || Meses.Count == 0)
                    return string.Empty;
                if (Meses.Count == 3)
                {
                    return Meses[0] switch
                    {
                        1 => "Q1",
                        4 => "Q2",
                        7 => "Q3",
                        10 => "Q4",
                        _ => $"T{Meses[0]}-{Meses[2]}"
                    };
                }
                if (Meses.Count == 12)
                {
                    return Anio.ToString();
                }
                DateTime date = new DateTime(Anio, Meses[0], 1);
                return date.ToString("MMMM", cultureEs);
            }
        }
    }
}
