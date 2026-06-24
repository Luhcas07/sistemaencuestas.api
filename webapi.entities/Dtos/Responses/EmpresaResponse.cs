using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class EmpresaResponse(Empresa empresa)
    {
        private readonly Empresa _empresa = empresa;

        public Guid Id => _empresa.Id;

        public string? Nombre => _empresa.Nombre;

        public string? Descripcion => _empresa.Descripcion;

        public string? UrlImagen => _empresa.UrlImagen;
    }
}
