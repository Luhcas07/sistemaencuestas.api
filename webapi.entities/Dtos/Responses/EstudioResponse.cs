using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class EstudioResponse(Estudio estudio)
    {
        private readonly Estudio _estudio = estudio;

        public Guid Id => _estudio.Id;

        public string Nombre => _estudio.Nombre;

        public string? Descripcion => _estudio.Descripcion;

        public string UrlImagen => _estudio.UrlImagen;

        public bool Estado => _estudio.Estado;
    }
}
