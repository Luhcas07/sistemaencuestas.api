namespace webapi.entities.Dtos.Requests
{
    public class ListPeriodoRequest
    {
        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }

        public Guid? IdConcesionario { get; set; }

        public Guid? IdAsesor { get; set; }

        public int Rango { get; set; }

        public int? Anio { get; set; }
    }
}
