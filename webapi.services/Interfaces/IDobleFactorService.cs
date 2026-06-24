namespace webapi.services.Interfaces
{
    public interface IDobleFactorService
    {
        (string sessionId, string codigo) GenerarCodigo(Guid idUsuario);

        bool ValidarCodigo(string sessionId, string codigo, out Guid idUsuario);
    }
}
