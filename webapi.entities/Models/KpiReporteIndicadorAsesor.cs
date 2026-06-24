using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class KpiReporteIndicadorAsesor
{
    public int Id { get; set; }

    public int IdKpiReporteAsesor { get; set; }

    public int IdIndicador { get; set; }

    public decimal CsCalculado { get; set; }

    public int? Cantidad { get; set; }

    public virtual Indicador IdIndicadorNavigation { get; set; } = null!;

    public virtual KpiReporteAsesor IdKpiReporteAsesorNavigation { get; set; } = null!;
}
