namespace webapi.utils.Interfaces
{
    public interface IGraphEnviarCorreoUtil
    {
        Task EnviarCorreoAsync(string para, string asunto, string cuerpo, bool esHtml = true);
    }
}
