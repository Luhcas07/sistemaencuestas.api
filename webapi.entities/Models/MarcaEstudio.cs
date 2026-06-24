using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class MarcaEstudio
{
    public Guid IdMarca { get; set; }

    public Guid IdEstudio { get; set; }

    public virtual Estudio IdEstudioNavigation { get; set; } = null!;

    public virtual Marca IdMarcaNavigation { get; set; } = null!;

    public virtual ICollection<Area> IdArea { get; set; } = new List<Area>();
}
