namespace webapi.entities.Dtos.Requests.Empresa
{
    public class ListConcesionarioRequest
    {
        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }
    }
}
