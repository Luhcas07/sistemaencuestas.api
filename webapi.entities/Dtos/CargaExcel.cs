namespace webapi.entities.Dtos
{
    public class CargaExcel
    {
        public string Hoja { get; set; } = string.Empty;

        public string Archivo { get; set; } = string.Empty;

        public List<string> Titulos { get; set; } = new();

        public List<FilaExcel> Filas { get; set; } = new();

        public int TotalFilas => Filas.Count;

        public int TotalColumnas => Titulos.Count;
    }
}
