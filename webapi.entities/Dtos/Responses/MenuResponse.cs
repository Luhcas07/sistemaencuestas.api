using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class MenuResponse(Menu menu)
    {
        private readonly Menu _menu = menu;

        public Guid Id => _menu.Id;

        public string Nombre => _menu.Nombre;

        public string? Descripcion => _menu.Descripcion;

        public string Icono => _menu.Icono;

        public string Ruta => _menu.Ruta;

        public bool Estado => _menu.Estado;
    }
}
