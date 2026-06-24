namespace webapi.entities.Dtos.Requests.Asesor
{
    public class ListAsesorRequest
    {
        public Guid IdArea { get; set; }

        public Guid? IdConcesionario { get; set; }

        public Guid? IdLocalidad { get; set; }
    }
}
