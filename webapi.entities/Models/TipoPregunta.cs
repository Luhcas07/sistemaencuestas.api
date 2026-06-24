using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class TipoPregunta
{
    public string Id { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public virtual ICollection<Pregunta> Pregunta { get; set; } = new List<Pregunta>();
}
