using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class CondicionPregunta
{
    public int Id { get; set; }

    public int IdPregunta { get; set; }

    public int IdPreguntaRef { get; set; }

    public string Operador { get; set; } = null!;

    public int? ValorMin { get; set; }

    public int? ValorMax { get; set; }

    public string? ValorIgual { get; set; }

    public virtual Pregunta IdPreguntaNavigation { get; set; } = null!;

    public virtual Pregunta IdPreguntaRefNavigation { get; set; } = null!;
}
