using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class KpiReporteGeneral
{
    public int Id { get; set; }

    public Guid IdMarca { get; set; }

    public Guid IdEstudio { get; set; }

    public Guid IdArea { get; set; }

    public Guid? IdConcesionario { get; set; }

    public Guid IdRegion { get; set; }

    public int Mes { get; set; }

    public int Anio { get; set; }

    public int Cantidad { get; set; }

    public decimal CsCalculado { get; set; }

    public decimal CsAsesorCalculado { get; set; }

    public decimal CsEntregaCalculado { get; set; }

    public int? CantidadPromotor { get; set; }

    public int? CantidadNeutral { get; set; }

    public int? CantidadDetractor { get; set; }

    public Guid? IdLocalidad { get; set; }

    public virtual Area IdAreaNavigation { get; set; } = null!;

    public virtual Concesionario? IdConcesionarioNavigation { get; set; }

    public virtual Estudio IdEstudioNavigation { get; set; } = null!;

    public virtual Localidad? IdLocalidadNavigation { get; set; }

    public virtual Marca IdMarcaNavigation { get; set; } = null!;

    public virtual Region IdRegionNavigation { get; set; } = null!;

    public virtual ICollection<KpiReporteIndicadorGeneral> KpiReporteIndicadorGeneral { get; set; } = new List<KpiReporteIndicadorGeneral>();
}
