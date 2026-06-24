namespace webapi.entities.Dtos.Requests.Atencion
{
    public class UpdateAtencionRequest
    {
        public int Id { get; set; }

        public Guid IdAsesor { get; set; }

        public string? Cliente { get; set; }

        public string? Contacto { get; set; }

        public string? Telefono1 { get; set; }

        public string? Telefono2 { get; set; }

        public string? Placa { get; set; }

        public string? Modelo { get; set; }

        public string? AnioFabricacion { get; set; }

        public string? Descripcion { get; set; }

        public int? TipoOt { get; set; }

        public int? TipoOt1 { get; set; }

        public decimal? Odometro { get; set; }

        public string? NumeroOt { get; set; }

        public string? Serie { get; set; }

        public DateTime? FechaApertura { get; set; }

        public DateTime? FechaEntrega { get; set; }

        public DateTime FechaCreacion { get; set; }
    }
}
