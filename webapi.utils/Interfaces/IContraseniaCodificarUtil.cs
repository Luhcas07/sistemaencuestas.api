namespace webapi.utils.Interfaces
{
    public interface IContraseniaCodificarUtil
    {
        string CodificarContrasenia(string contrasenia);

        bool VerificarContrasenia(string contrasenia, string contraseñacodificada);
    }
}
