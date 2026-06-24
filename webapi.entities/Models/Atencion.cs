using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Atencion
{
    public int Id { get; set; }

    public Guid IdMarca { get; set; }

    public Guid IdEstudio { get; set; }

    public Guid IdArea { get; set; }

    public Guid IdConcesionario { get; set; }

    public Guid IdAsesor { get; set; }

    public string? Cliente { get; set; }

    public string? Contacto { get; set; }

    public string? Telefono1 { get; set; }

    public string? Telefono2 { get; set; }

    public string? Placa { get; set; }

    public string? Modelo { get; set; }

    public string? AnioFabricacion { get; set; }

    public string? Descripcion { get; set; }

    public int? TipoOt { get; set; }

    public int? TipoOt1 { get; set; }

    public decimal? Odometro { get; set; }

    public string? NumeroOt { get; set; }

    public string? Serie { get; set; }

    public DateTime? FechaApertura { get; set; }

    public DateTime? FechaEntrega { get; set; }

    public DateTime FechaCreacion { get; set; }

    public int? IdEstadoAtencion { get; set; }

    public int? IdCuestionario { get; set; }

    public Guid? IdLocalidad { get; set; }

    public virtual Encuesta? Encuesta { get; set; }

    public virtual Area IdAreaNavigation { get; set; } = null!;

    public virtual Asesor IdAsesorNavigation { get; set; } = null!;

    public virtual Concesionario IdConcesionarioNavigation { get; set; } = null!;

    public virtual Cuestionario? IdCuestionarioNavigation { get; set; }

    public virtual EstadoAtencion? IdEstadoAtencionNavigation { get; set; }

    public virtual Estudio IdEstudioNavigation { get; set; } = null!;

    public virtual Localidad? IdLocalidadNavigation { get; set; }

    public virtual Marca IdMarcaNavigation { get; set; } = null!;
}
