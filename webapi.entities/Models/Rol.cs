using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Rol
{
    public Guid Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public virtual ICollection<RolMenu> RolMenu { get; set; } = new List<RolMenu>();

    public virtual ICollection<Usuario> Usuario { get; set; } = new List<Usuario>();
}
