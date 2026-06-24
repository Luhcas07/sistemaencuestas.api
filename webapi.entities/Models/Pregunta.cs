using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Pregunta
{
    public int Id { get; set; }

    public int IdCuestionario { get; set; }

    public string IdTipoPregunta { get; set; } = null!;

    public int? IdIndicador { get; set; }

    public string Numero { get; set; } = null!;

    public string Texto { get; set; } = null!;

    public bool Obligatorio { get; set; }

    public bool Estado { get; set; }

    public virtual ICollection<CondicionPregunta> CondicionPreguntaIdPreguntaNavigation { get; set; } = new List<CondicionPregunta>();

    public virtual ICollection<CondicionPregunta> CondicionPreguntaIdPreguntaRefNavigation { get; set; } = new List<CondicionPregunta>();

    public virtual Cuestionario IdCuestionarioNavigation { get; set; } = null!;

    public virtual Indicador? IdIndicadorNavigation { get; set; }

    public virtual TipoPregunta IdTipoPreguntaNavigation { get; set; } = null!;

    public virtual ICollection<Respuesta> Respuesta { get; set; } = new List<Respuesta>();
}
