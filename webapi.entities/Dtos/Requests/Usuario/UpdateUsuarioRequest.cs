namespace webapi.entities.Dtos.Requests.Usuario
{
    public class UpdateUsuarioRequest
    {
        public Guid Id { get; set; }

        public Guid IdRol { get; set; }

        public string NombreUsuario { get; set; } = null!;

        public string Correo { get; set; } = null!;

        public string PrimerNombre { get; set; } = null!;

        public string? SegundoNombre { get; set; }

        public string ApellidoPaterno { get; set; } = null!;

        public string? ApellidoMaterno { get; set; }

        public Guid? MarcaAsignada { get; set; }

        public Guid? AreaAsignada { get; set; }

        public Guid? ConcesionarioAsignado { get; set; }

        public Guid? LocalAsignado { get; set; }
    }
}
