using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class UsuarioMarca
{
    public Guid IdUsuario { get; set; }

    public Guid IdMarca { get; set; }

    public bool Asignado { get; set; }

    public virtual Marca IdMarcaNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
