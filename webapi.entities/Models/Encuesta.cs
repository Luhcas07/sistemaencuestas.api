using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Encuesta
{
    public int Id { get; set; }

    public int IdAtencion { get; set; }

    public Guid? RealizadoPor { get; set; }

    public DateTime RealizadoEn { get; set; }

    public string? Observacion { get; set; }

    public int CantidadLlamada { get; set; }

    public int? IdHotAlert { get; set; }

    public decimal? CsAsesor { get; set; }

    public decimal? CsEntregar { get; set; }

    public decimal? CsGeneral { get; set; }

    public virtual Atencion IdAtencionNavigation { get; set; } = null!;

    public virtual Usuario? RealizadoPorNavigation { get; set; }

    public virtual ICollection<Respuesta> Respuesta { get; set; } = new List<Respuesta>();
}
