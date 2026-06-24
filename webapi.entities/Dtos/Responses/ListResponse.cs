namespace webapi.entities.Dtos.Responses
{
    public class ListResponse<M>
    {
        public List<M> Lista { get; set; } = new List<M>();

        public int Pagina { get; set; } = 1;

        public int TamanioPagina => Lista.Count;

        public int Total { get; set; } = 0;
    }
}
