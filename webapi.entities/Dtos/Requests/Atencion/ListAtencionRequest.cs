namespace webapi.entities.Dtos.Requests.Atencion
{
    public class ListAtencionRequest
    {
        public int Pagina { get; set; } = 1;

        public int TamanioPagina { get; set; } = 10;

        public string? Buscar { get; set; } = null;

        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }

        public Guid? IdConcesionario { get; set; }

        public Guid? IdLocalidad { get; set; }

        public int? IdEstadoAtencion { get; set; }

        public int Anio { get; set; }

        public int? Mes { get; set; }
    }
}
