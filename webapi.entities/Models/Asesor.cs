using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Asesor
{
    public Guid Id { get; set; }

    public Guid IdConcesionario { get; set; }

    public Guid IdArea { get; set; }

    public string? Codigo { get; set; }

    public string NombreCompleto { get; set; } = null!;

    public bool Estado { get; set; }

    public string? Dni { get; set; }

    public string? Correo { get; set; }

    public Guid? IdLocalidad { get; set; }

    public virtual ICollection<Atencion> Atencion { get; set; } = new List<Atencion>();

    public virtual Area IdAreaNavigation { get; set; } = null!;

    public virtual Concesionario IdConcesionarioNavigation { get; set; } = null!;

    public virtual Localidad? IdLocalidadNavigation { get; set; }

    public virtual ICollection<KpiCsAsesor> KpiCsAsesor { get; set; } = new List<KpiCsAsesor>();

    public virtual ICollection<KpiCsEntrega> KpiCsEntrega { get; set; } = new List<KpiCsEntrega>();

    public virtual ICollection<KpiCsIndicadorAsesor> KpiCsIndicadorAsesor { get; set; } = new List<KpiCsIndicadorAsesor>();

    public virtual ICollection<KpiCsIndicadorEntrega> KpiCsIndicadorEntrega { get; set; } = new List<KpiCsIndicadorEntrega>();

    public virtual ICollection<KpiReporteAsesor> KpiReporteAsesor { get; set; } = new List<KpiReporteAsesor>();
}
