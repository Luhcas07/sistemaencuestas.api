using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Respuesta
{
    public int Id { get; set; }

    public int IdEncuesta { get; set; }

    public int IdPregunta { get; set; }

    public int? IdIndicador { get; set; }

    public string TipoRespuesta { get; set; } = null!;

    public string? RespuestaTexto { get; set; }

    public string? TipoCliente { get; set; }

    public bool EsNps { get; set; }

    public virtual ICollection<HotAlert> HotAlert { get; set; } = new List<HotAlert>();

    public virtual Encuesta IdEncuestaNavigation { get; set; } = null!;

    public virtual Indicador? IdIndicadorNavigation { get; set; }

    public virtual Pregunta IdPreguntaNavigation { get; set; } = null!;
}
