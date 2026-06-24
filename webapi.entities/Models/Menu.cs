using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Menu
{
    public Guid Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public string Icono { get; set; } = null!;

    public string Ruta { get; set; } = null!;

    public bool Estado { get; set; }

    public virtual ICollection<RolMenu> RolMenu { get; set; } = new List<RolMenu>();
}
