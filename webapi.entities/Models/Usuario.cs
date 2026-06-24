using System;
using System.Collections.Generic;

namespace webapi.entities.Models;

public partial class Usuario
{
    public Guid Id { get; set; }

    public Guid IdRol { get; set; }

    public string NombreUsuario { get; set; } = null!;

    public string Contrasenia { get; set; } = null!;

    public string Correo { get; set; } = null!;

    public string PrimerNombre { get; set; } = null!;

    public string? SegundoNombre { get; set; }

    public string ApellidoPaterno { get; set; } = null!;

    public string? ApellidoMaterno { get; set; }

    public bool Estado { get; set; }

    public DateTime? UltimaSesion { get; set; }

    public virtual ICollection<Encuesta> Encuesta { get; set; } = new List<Encuesta>();

    public virtual Rol IdRolNavigation { get; set; } = null!;

    public virtual ICollection<UsuarioArea> UsuarioArea { get; set; } = new List<UsuarioArea>();

    public virtual ICollection<UsuarioConcesionario> UsuarioConcesionario { get; set; } = new List<UsuarioConcesionario>();

    public virtual ICollection<UsuarioLocalidad> UsuarioLocalidad { get; set; } = new List<UsuarioLocalidad>();

    public virtual ICollection<UsuarioMarca> UsuarioMarca { get; set; } = new List<UsuarioMarca>();
}
