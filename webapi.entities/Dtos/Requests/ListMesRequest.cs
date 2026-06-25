namespace webapi.entities.Dtos.Requests
{
    public class ListMesRequest
    {
        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }

        public Guid? IdConcesionario { get; set; }

        public Guid? IdLocalidad { get; set; }

        public Guid? IdAsesor { get; set; }

        public int? IdEstadoAtencion { get; set; }

        public int Anio { get; set; }
    }
}
