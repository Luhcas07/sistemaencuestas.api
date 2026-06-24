namespace webapi.entities.Dtos.Requests.Asesor
{
    public class AddAsesorRequest
    {
        public Guid IdConcesionario { get; set; }

        public Guid IdLocalidad { get; set; }

        public Guid IdArea { get; set; }

        public string? Codigo { get; set; }

        public string? NombreCompleto { get; set; }

        public string? Dni { get; set; }
    }
}
