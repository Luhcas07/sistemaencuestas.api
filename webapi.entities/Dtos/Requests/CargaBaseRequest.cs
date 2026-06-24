namespace webapi.entities.Dtos.Requests
{
    public class CargaBaseRequest
    {
        public CargaExcel? Datos { get; set; }

        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }
    }
}
