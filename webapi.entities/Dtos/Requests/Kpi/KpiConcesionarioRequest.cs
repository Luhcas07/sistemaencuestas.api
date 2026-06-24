namespace webapi.entities.Dtos.Requests.Kpi
{
    public class KpiConcesionarioRequest
    {
        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }

        public Guid? IdConcesionario { get; set; }

        public Guid? IdLocalidad { get; set; }

        public List<PeriodoRequest> Periodos { get; set; } = new List<PeriodoRequest>();
    }
}
