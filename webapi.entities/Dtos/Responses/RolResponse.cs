using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class RolResponse(Rol rol)
    {
        private readonly Rol _rol = rol;

        public Guid Id => _rol.Id;

        public string Nombre => _rol.Nombre;

        public string Descripcion => _rol.Descripcion;
    }
}
