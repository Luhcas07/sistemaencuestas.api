namespace webapi.entities.Dtos.Requests
{
    public class DescargaBaseRequest
    {
        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }

        public Guid IdRol { get; set; }

        public int Anio { get; set; }

        public Guid? IdConcesionario { get; set; }

        public Guid? IdLocalidad { get; set; }

        public int? Mes { get; set; }
    }
}
