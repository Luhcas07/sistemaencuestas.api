using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Empresa
{
    public Guid Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public string? UrlImagen { get; set; }

    public virtual ICollection<Marca> Marca { get; set; } = new List<Marca>();
}
