using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Concesionario
{
    public Guid Id { get; set; }

    public Guid IdMarca { get; set; }

    public string Nombre { get; set; } = null!;

    public bool Estado { get; set; }

    public virtual ICollection<Asesor> Asesor { get; set; } = new List<Asesor>();

    public virtual ICollection<Atencion> Atencion { get; set; } = new List<Atencion>();

    public virtual Marca IdMarcaNavigation { get; set; } = null!;

    public virtual ICollection<KpiCsAsesor> KpiCsAsesor { get; set; } = new List<KpiCsAsesor>();

    public virtual ICollection<KpiCsConcesionario> KpiCsConcesionario { get; set; } = new List<KpiCsConcesionario>();

    public virtual ICollection<KpiCsEntrega> KpiCsEntrega { get; set; } = new List<KpiCsEntrega>();

    public virtual ICollection<KpiCsIndicadorAsesor> KpiCsIndicadorAsesor { get; set; } = new List<KpiCsIndicadorAsesor>();

    public virtual ICollection<KpiCsIndicadorConcesionario> KpiCsIndicadorConcesionario { get; set; } = new List<KpiCsIndicadorConcesionario>();

    public virtual ICollection<KpiCsIndicadorEntrega> KpiCsIndicadorEntrega { get; set; } = new List<KpiCsIndicadorEntrega>();

    public virtual ICollection<KpiNpsConcesionario> KpiNpsConcesionario { get; set; } = new List<KpiNpsConcesionario>();

    public virtual ICollection<KpiReporteAsesor> KpiReporteAsesor { get; set; } = new List<KpiReporteAsesor>();

    public virtual ICollection<KpiReporteConcesionario> KpiReporteConcesionario { get; set; } = new List<KpiReporteConcesionario>();

    public virtual ICollection<KpiReporteGeneral> KpiReporteGeneral { get; set; } = new List<KpiReporteGeneral>();

    public virtual ICollection<Localidad> Localidad { get; set; } = new List<Localidad>();

    public virtual ICollection<UsuarioConcesionario> UsuarioConcesionario { get; set; } = new List<UsuarioConcesionario>();
}
