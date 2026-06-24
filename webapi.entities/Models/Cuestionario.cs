using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Cuestionario
{
    public int Id { get; set; }

    public Guid IdMarca { get; set; }

    public Guid IdEstudio { get; set; }

    public Guid IdArea { get; set; }

    public DateTime FechaUsoInicio { get; set; }

    public DateTime? FechaUsoFin { get; set; }

    public bool Estado { get; set; }

    public virtual ICollection<Atencion> Atencion { get; set; } = new List<Atencion>();

    public virtual Area IdAreaNavigation { get; set; } = null!;

    public virtual Estudio IdEstudioNavigation { get; set; } = null!;

    public virtual Marca IdMarcaNavigation { get; set; } = null!;

    public virtual ICollection<Pregunta> Pregunta { get; set; } = new List<Pregunta>();
}
