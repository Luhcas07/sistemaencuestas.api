using System.Globalization;
using System.Text;
using webapi.entities.Dtos.Requests;
using webapi.utils.Interfaces;

namespace webapi.utils.Utils
{
    public class EtiquetaUtil : IEtiquetaUtil
    {
        public string GenerarEtiqueta(PeriodoRequest periodo, CultureInfo culture)
        {
            List<int> meses = periodo.MesesOrdenados();
            if (meses == null || meses.Count == 0 || meses.Count >= 12)
            {
                return periodo.Anio.ToString();
            }
            StringBuilder etiqueta = new StringBuilder();
            int index = 0;
            foreach (int numbermonth in meses)
            {
                DateTime fecha = new DateTime(periodo.Anio, numbermonth, 2);
                etiqueta.Append(fecha.ToString("MMM", culture));
                if (index < meses.Count - 1)
                {
                    etiqueta.Append(" - ");
                }
                index++;
            }
            if (etiqueta.Length == 0)
                return periodo.Anio.ToString();
            return $"{etiqueta}{Environment.NewLine}{periodo.Anio}";
        }
    }
}
