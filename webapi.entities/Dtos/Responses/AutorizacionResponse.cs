using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class AutorizacionResponse(Usuario usuario)
    {
        private readonly Usuario _usuario = usuario;

        public UsuarioResponse Usuario => new UsuarioResponse(_usuario);

        public Guid IdUsuario => _usuario.Id;

        public Guid IdRol => _usuario.IdRol;

        public string? Token { get; set; }

        public List<MenuResponse> Menus { get; set; } = new List<MenuResponse>();

        public List<EmpresaResponse>? Empresas { get; set; }

        public List<MarcaResponse>? Marcas { get; set; }

        public List<ConcesionarioResponse>? Concesionarios { get; set; }

        public List<LocalidadResponse>? Localidades { get; set; }

        public List<AreaResponse>? Areas { get; set; }
    }
}
