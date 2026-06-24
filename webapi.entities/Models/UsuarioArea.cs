using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class UsuarioArea
{
    public Guid IdUsuario { get; set; }

    public Guid IdArea { get; set; }

    public bool Asignado { get; set; }

    public virtual Area IdAreaNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
