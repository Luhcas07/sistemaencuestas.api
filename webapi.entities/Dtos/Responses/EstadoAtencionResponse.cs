using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class EstadoAtencionResponse(EstadoAtencion estado)
    {
        private readonly EstadoAtencion _estado = estado;

        public int Id => _estado.Id;

        public string Nombre => _estado.Nombre;
    }
}
