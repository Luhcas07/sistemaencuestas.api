using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class ConcesionarioResponse(Concesionario concesionario)
    {
        private readonly Concesionario _concesionario = concesionario;

        public Guid Id => _concesionario.Id;

        public string Nombre => _concesionario.Nombre;
    }
}
