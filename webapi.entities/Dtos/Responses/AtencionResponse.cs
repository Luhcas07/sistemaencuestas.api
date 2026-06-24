using webapi.entities.Models;

namespace webapi.entities.Dtos.Responses
{
    public class AtencionResponse(Atencion atencion)
    {
        private readonly Atencion _atencion = atencion;

        public int Id => _atencion.Id;

        public string? Cliente => _atencion.Cliente;

        public string? Contacto => _atencion.Contacto;

        public string? Telefono1 => _atencion.Telefono1;

        public string? Telefono2 => _atencion.Telefono2;

        public string? Placa => _atencion.Placa;

        public string? Modelo => _atencion.Modelo;

        public string? AnioFabricacion => _atencion.AnioFabricacion;

        public string? Descripcion => _atencion.Descripcion;

        public int? TipoOt => _atencion.TipoOt;

        public int? TipoOt1 => _atencion.TipoOt1;

        public decimal? Odometro => _atencion.Odometro;

        public string? NumeroOt => _atencion.NumeroOt;

        public string? Serie => _atencion.Serie;

        public DateTime? FechaApertura => _atencion.FechaApertura;

        public DateTime? FechaEntrega => _atencion.FechaEntrega;

        public DateTime FechaCreacion => _atencion.FechaCreacion;

        public int? IdEstadoAtencion => _atencion.IdEstadoAtencion;

        public int? IdCuestionario => _atencion.IdCuestionario;

        public EncuestaResponse? Encuesta { get; set; }

        public AreaResponse Area => new AreaResponse(_atencion.IdAreaNavigation);

        public AsesorResponse Asesor => new AsesorResponse(_atencion.IdAsesorNavigation);

        public LocalidadResponse Localidad => new LocalidadResponse(_atencion.IdLocalidadNavigation ?? new Localidad());

        public ConcesionarioResponse Concesionario => new ConcesionarioResponse(_atencion.IdConcesionarioNavigation);

        public CuestionarioResponse? Cuestionario => _atencion.IdCuestionarioNavigation == null ? null : new CuestionarioResponse(_atencion.IdCuestionarioNavigation);

        public EstadoAtencionResponse? EstadoAtencion => _atencion.IdEstadoAtencionNavigation == null ? null : new EstadoAtencionResponse(_atencion.IdEstadoAtencionNavigation);

        public EstudioResponse Estudio => new EstudioResponse(_atencion.IdEstudioNavigation);

        public MarcaResponse Marca => new MarcaResponse(_atencion.IdMarcaNavigation);
    }
}
