using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using webapi.utils.Interfaces;

namespace webapi.utils.Utils
{
    public class SesionUtil(IHttpContextAccessor httpContextAccessor) : ISesionUtil
    {
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        public Guid UsuarioSesion()
        {
            try
            {
                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext?.User?.Identity?.IsAuthenticated != true)
                {
                    return Guid.Empty;
                }
                var usuarioClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier);
                if (usuarioClaim == null || string.IsNullOrEmpty(usuarioClaim.Value))
                {
                    return Guid.Empty;
                }
                if (Guid.TryParse(usuarioClaim.Value, out Guid idUsuario))
                {
                    return idUsuario;
                }
                return Guid.Empty;
            }
            catch
            {
                return new Guid();
            }
        }
    }
}
