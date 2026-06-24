namespace webapi.entities.Dtos.Responses
{
    public class KpiAsesorResponse
    {
        public List<BarraResponse>? GraficoBarraAsesorCS { get; set; }

        public List<BarraResponse>? GraficoBarraEntregaCS { get; set; }

        public List<IndicadorResponse>? TablaIndicadorAsesorCs { get; set; }

        public List<IndicadorResponse>? TablaIndicadorEntregaCs { get; set; }

        public List<List<BarraResponse>>? GraficosBarraIndicadorAsesorCs { get; set; }

        public List<List<BarraResponse>>? GraficosBarraIndicadorEntregaCs { get; set; }
    }
}
