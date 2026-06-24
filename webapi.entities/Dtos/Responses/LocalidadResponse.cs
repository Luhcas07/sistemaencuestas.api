using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class LocalidadResponse(Localidad localidad)
    {
        private readonly Localidad _localidad = localidad;

        public Guid Id => _localidad.Id;

        public Guid IdConcesionario => _localidad.IdConcesionario;

        public Guid IdRegion => _localidad.IdRegion;

        public string Nombre => _localidad.Nombre;

        public string Codigo => _localidad.Codigo;
    }
}
