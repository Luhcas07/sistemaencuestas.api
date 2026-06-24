using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class UsuarioConcesionario
{
    public Guid IdUsuario { get; set; }

    public Guid IdConcesionario { get; set; }

    public bool Asignado { get; set; }

    public virtual Concesionario IdConcesionarioNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
