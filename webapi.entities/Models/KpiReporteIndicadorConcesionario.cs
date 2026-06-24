using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class KpiReporteIndicadorConcesionario
{
    public int Id { get; set; }

    public int IdKpiReporteConcesionario { get; set; }

    public int IdIndicador { get; set; }

    public decimal CsCalculated { get; set; }

    public int? Cantidad { get; set; }

    public virtual Indicador IdIndicadorNavigation { get; set; } = null!;

    public virtual KpiReporteConcesionario IdKpiReporteConcesionarioNavigation { get; set; } = null!;
}
