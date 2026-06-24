namespace webapi.entities.Dtos.Requests
{
    public class PeriodoRequest
    {
        public List<int> Meses { get; set; } = new List<int>();

        public int Anio { get; set; }

        public DateTime FechaInicio
        {
            get
            {
                if (Meses == null || Meses.Count == 0)
                    throw new InvalidOperationException("La lista de meses no puede estar vacío para fecha inicio.");
                return new DateTime(Anio, Meses[0], 1);
            }
        }

        public DateTime FechaFin
        {
            get
            {
                if (Meses == null || Meses.Count == 0)
                    throw new InvalidOperationException("La lista de meses no puede estar vacío para fecha fin.");
                var lastMonth = Meses[Meses.Count - 1];
                return new DateTime(Anio, lastMonth, 1).AddMonths(1);
            }
        }

        public List<int> MesesOrdenados()
        {
            return Meses?.OrderBy(m => m).ToList() ?? new List<int>();
        }
    }
}
