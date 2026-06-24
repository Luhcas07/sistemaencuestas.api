using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class KpiReporteAsesor
{
    public int Id { get; set; }

    public Guid IdMarca { get; set; }

    public Guid IdEstudio { get; set; }

    public Guid IdArea { get; set; }

    public Guid? IdConcesionario { get; set; }

    public Guid? IdAsesor { get; set; }

    public int Mes { get; set; }

    public int Anio { get; set; }

    public int Cantidad { get; set; }

    public decimal CsCalculado { get; set; }

    public Guid? IdLocalidad { get; set; }

    public virtual Area IdAreaNavigation { get; set; } = null!;

    public virtual Asesor? IdAsesorNavigation { get; set; }

    public virtual Concesionario? IdConcesionarioNavigation { get; set; }

    public virtual Estudio IdEstudioNavigation { get; set; } = null!;

    public virtual Localidad? IdLocalidadNavigation { get; set; }

    public virtual Marca IdMarcaNavigation { get; set; } = null!;

    public virtual ICollection<KpiReporteIndicadorAsesor> KpiReporteIndicadorAsesor { get; set; } = new List<KpiReporteIndicadorAsesor>();
}
