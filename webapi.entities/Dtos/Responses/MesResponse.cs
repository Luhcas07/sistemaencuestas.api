using System.Globalization;

namespace webapi.entities.Dtos.Responses
{
    public class MesResponse(int valor)
    {
        public int Valor => valor;

        private static readonly CultureInfo cultureEs = new CultureInfo("es-ES");

        public string Etiqueta
        {
            get
            {
                DateTime date = new DateTime(DateTime.Now.Year, valor, 1);
                return date.ToString("MMMM", cultureEs);
            }
        }
    }
}
