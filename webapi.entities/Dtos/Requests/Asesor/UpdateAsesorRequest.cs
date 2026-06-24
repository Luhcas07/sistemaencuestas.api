namespace webapi.entities.Dtos.Requests.Asesor
{
    public class UpdateAsesorRequest
    {
        public Guid Id { get; set; }

        public Guid IdConcesionario { get; set; }

        public Guid IdLocalidad { get; set; }

        public Guid IdArea { get; set; }

        public string? Codigo { get; set; }

        public string? NombreCompleto { get; set; }

        public string? Dni { get; set; }
    }
}
