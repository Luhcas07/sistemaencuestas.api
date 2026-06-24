using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class HotAlert
{
    public int Id { get; set; }

    public int IdRespuesta { get; set; }

    public int Nota { get; set; }

    public string Mensaje { get; set; } = null!;

    public string? Justificacion { get; set; }

    public virtual Respuesta IdRespuestaNavigation { get; set; } = null!;
}
