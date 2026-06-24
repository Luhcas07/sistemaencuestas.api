using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Region
{
    public Guid Id { get; set; }

    public string? Nombre { get; set; }

    public virtual ICollection<KpiReporteConcesionario> KpiReporteConcesionario { get; set; } = new List<KpiReporteConcesionario>();

    public virtual ICollection<KpiReporteGeneral> KpiReporteGeneral { get; set; } = new List<KpiReporteGeneral>();

    public virtual ICollection<Localidad> Localidad { get; set; } = new List<Localidad>();
}
