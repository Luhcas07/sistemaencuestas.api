namespace webapi.services.Interfaces
{
    public interface IJwtService
    {
        string GenerarToken(Guid idusuario, Guid idrol);

        Task<string> ValidarTokenAsync(string? token);

        Task<bool> InvalidarTokenAsync(string token);
    }
}
