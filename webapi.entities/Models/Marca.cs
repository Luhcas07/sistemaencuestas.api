using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Marca
{
    public Guid Id { get; set; }

    public Guid IdEmpresa { get; set; }

    public string Nombre { get; set; } = null!;

    public string UrlImagen { get; set; } = null!;

    public virtual ICollection<Atencion> Atencion { get; set; } = new List<Atencion>();

    public virtual ICollection<Concesionario> Concesionario { get; set; } = new List<Concesionario>();

    public virtual ICollection<Cuestionario> Cuestionario { get; set; } = new List<Cuestionario>();

    public virtual Empresa IdEmpresaNavigation { get; set; } = null!;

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

    public virtual ICollection<MarcaEstudio> MarcaEstudio { get; set; } = new List<MarcaEstudio>();

    public virtual ICollection<UsuarioMarca> UsuarioMarca { get; set; } = new List<UsuarioMarca>();
}
