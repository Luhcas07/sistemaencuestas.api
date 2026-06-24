using System.Globalization;
using webapi.entities.Dtos.Requests;

namespace webapi.utils.Interfaces
{
    public interface IEtiquetaUtil
    {
        string GenerarEtiqueta(PeriodoRequest periodo, CultureInfo culture);
    }
}
