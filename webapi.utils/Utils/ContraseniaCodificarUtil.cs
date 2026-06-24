using webapi.utils.Interfaces;

namespace webapi.utils.Utils
{
    public class ContraseniaCodificarUtil : IContraseniaCodificarUtil
    {
        public string CodificarContrasenia(string contrasenia)
        {
            return BCrypt.Net.BCrypt.EnhancedHashPassword(contrasenia, 12);
        }

        public bool VerificarContrasenia(string contrasenia, string contraseñacodificada)
        {
            return BCrypt.Net.BCrypt.EnhancedVerify(contrasenia, contraseñacodificada);
        }
    }
}
