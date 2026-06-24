using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Indicador
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public virtual ICollection<KpiCsIndicadorAsesor> KpiCsIndicadorAsesor { get; set; } = new List<KpiCsIndicadorAsesor>();

    public virtual ICollection<KpiCsIndicadorConcesionario> KpiCsIndicadorConcesionario { get; set; } = new List<KpiCsIndicadorConcesionario>();

    public virtual ICollection<KpiCsIndicadorEntrega> KpiCsIndicadorEntrega { get; set; } = new List<KpiCsIndicadorEntrega>();

    public virtual ICollection<KpiReporteIndicadorAsesor> KpiReporteIndicadorAsesor { get; set; } = new List<KpiReporteIndicadorAsesor>();

    public virtual ICollection<KpiReporteIndicadorConcesionario> KpiReporteIndicadorConcesionario { get; set; } = new List<KpiReporteIndicadorConcesionario>();

    public virtual ICollection<KpiReporteIndicadorGeneral> KpiReporteIndicadorGeneral { get; set; } = new List<KpiReporteIndicadorGeneral>();

    public virtual ICollection<Pregunta> Pregunta { get; set; } = new List<Pregunta>();

    public virtual ICollection<Respuesta> Respuesta { get; set; } = new List<Respuesta>();
}
