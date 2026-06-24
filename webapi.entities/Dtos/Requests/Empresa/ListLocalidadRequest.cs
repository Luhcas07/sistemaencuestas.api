namespace webapi.entities.Dtos.Requests.Empresa
{
    public class ListLocalidadRequest
    {
        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }

        public Guid? IdConcesionario { get; set; }
    }
}
