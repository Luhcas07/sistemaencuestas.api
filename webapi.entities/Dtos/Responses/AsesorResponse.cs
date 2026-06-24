using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class AsesorResponse(Asesor asesor)
    {
        private readonly Asesor _asesor = asesor;

        public Guid Id => _asesor.Id;

        public string? Codigo => _asesor.Codigo;

        public string NombreCompleto => _asesor.NombreCompleto;

        public bool Estado => _asesor.Estado;

        public string? Dni => _asesor.Dni;
    }
}
