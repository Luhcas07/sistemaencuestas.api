using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class UsuarioResponse(Usuario usuario)
    {
        private readonly Usuario _usuario = usuario;

        public Guid Id => _usuario.Id;

        public string NombreUsuario => _usuario.NombreUsuario;

        public string Correo => _usuario.Correo;

        public string PrimerNombre => _usuario.PrimerNombre;

        public string? SegundoNombre => _usuario.SegundoNombre;

        public string ApellidoPaterno => _usuario.ApellidoPaterno;

        public string? ApellidoMaterno => _usuario.ApellidoMaterno;

        public bool Estado => _usuario.Estado;

        public DateTimeOffset? UltimaSesion =>
            _usuario.UltimaSesion.HasValue
                ? new DateTimeOffset(_usuario.UltimaSesion.Value, TimeSpan.Zero)
                : null;

        public RolResponse Rol => new RolResponse(_usuario.IdRolNavigation);

        public List<EmpresaResponse>? Empresas { get; set; }

        public List<MarcaResponse>? Marcas { get; set; }

        public List<ConcesionarioResponse>? Concesionarios { get; set; }

        public List<AreaResponse>? Areas { get; set; }
    }
}
