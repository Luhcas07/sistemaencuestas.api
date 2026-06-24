using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class MarcaResponse(Marca marca)
    {
        private readonly Marca _marca = marca;

        public Guid Id => _marca.Id;

        public Guid IdEmpresa => _marca.IdEmpresa;

        public string Nombre => _marca.Nombre;

        public string UrlImagen => _marca.UrlImagen;
    }
}
