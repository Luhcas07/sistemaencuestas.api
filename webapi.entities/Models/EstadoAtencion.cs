using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class EstadoAtencion
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public virtual ICollection<Atencion> Atencion { get; set; } = new List<Atencion>();
}
