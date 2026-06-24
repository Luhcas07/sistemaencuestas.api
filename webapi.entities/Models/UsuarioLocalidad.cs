using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class UsuarioLocalidad
{
    public Guid IdUsuario { get; set; }

    public Guid IdLocalidad { get; set; }

    public bool Asignado { get; set; }

    public virtual Localidad IdLocalidadNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
