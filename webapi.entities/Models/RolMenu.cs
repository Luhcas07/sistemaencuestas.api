using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class RolMenu
{
    public Guid IdRol { get; set; }

    public Guid IdMenu { get; set; }

    public bool Asignado { get; set; }

    public virtual Menu IdMenuNavigation { get; set; } = null!;

    public virtual Rol IdRolNavigation { get; set; } = null!;
}
