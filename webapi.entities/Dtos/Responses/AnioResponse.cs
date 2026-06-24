namespace webapi.entities.Dtos.Responses
{
    public class AnioResponse(int valor)
    {
        public int Valor => valor;

        public string Etiqueta => valor.ToString();
    }
}
