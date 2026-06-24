namespace webapi.entities.Dtos.Responses
{
    public class KpiConcesionarioResponse
    {
        public List<BarraResponse>? GraficoBarraConcesionarioCS { get; set; }

        public List<BarraResponse>? GraficoBarraConcesionarioNPS { get; set; }

        public List<PieResponse>? PieConcesionarioNPS { get; set; }

        public List<IndicadorResponse>? IndicadorTablaConcesionarioCs { get; set; }

        public decimal? CalculadoConcesionarioCS { get; set; }

        public List<List<BarraResponse>>? GraficosBarraIndicadorConcesionarioCs { get; set; }
    }
}
