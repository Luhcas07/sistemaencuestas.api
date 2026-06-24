namespace webapi.entities.Dtos.Requests.Encuesta
{
    public class ListEncuestaRequest
    {
        public int Pagina { get; set; } = 1;

        public int TamanioPagina { get; set; } = 10;

        public string? Buscar { get; set; } = null;

        public Guid IdMarca { get; set; }

        public Guid IdEstudio { get; set; }

        public Guid IdArea { get; set; }

        public Guid? IdConcesionario { get; set; } = Guid.Empty;

        public Guid? IdLocalidad { get; set; } = Guid.Empty;

        public Guid? IdAsesor { get; set; } = Guid.Empty;

        public int? IdEstadoAtencion { get; set; }

        public bool TieneHotAlert { get; set; } = false;

        public bool? EsNeutro { get; set; } = null;
        
        public int Anio { get; set; } = 0;

        public int? Mes { get; set; }
    }
}
