namespace webapi.entities.Dtos.Requests.Usuario
{
    public class ListUsuarioRequest
    {
        public int Pagina { get; set; } = 1;

        public int TamanioPagina { get; set; } = 10;

        public string? Buscar { get; set; } = null;

        public bool? Estado { get; set; }

        public Guid? IdRol { get; set; } = null;

        public List<Guid>? Marcas { get; set; } = null;

        public List<Guid>? Concesionarios { get; set; } = null;

        public List<Guid>? Locales { get; set; } = null;

        public List<Guid>? Areas { get; set; } = null;
    }
}
