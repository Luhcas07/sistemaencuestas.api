using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class AreaResponse(Area area)
    {
        private readonly Area _area = area;

        public Guid Id => _area.Id;

        public string Nombre => _area.Nombre;

        public string? Descripcion => _area.Descripcion;

        public string UrlImagen => _area.UrlImagen;

        public bool Estado => _area.Estado;
    }
}
