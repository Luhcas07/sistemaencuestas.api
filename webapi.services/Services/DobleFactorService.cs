using Microsoft.Extensions.Caching.Memory;
using webapi.services.Interfaces;

namespace webapi.services.Services
{
    public class DobleFactorService : IDobleFactorService
    {
        private readonly IMemoryCache _cache;
        private static readonly TimeSpan _expiracion = TimeSpan.FromMinutes(10);

        public DobleFactorService(IMemoryCache cache)
        {
            _cache = cache;
        }

        public (string sessionId, string codigo) GenerarCodigo(Guid idUsuario)
        {
            string claveAnterior = $"2fa_usuario_{idUsuario}";
            if (_cache.TryGetValue(claveAnterior, out string? sessionIdAnterior) 
                && sessionIdAnterior != null)
            {
                _cache.Remove(sessionIdAnterior);
                _cache.Remove(claveAnterior);
            }
            string codigo = new Random().Next(100000, 999999).ToString();
            string sessionId = Guid.NewGuid().ToString();
            var entrada = new CodigoDosFactor
            {
                IdUsuario = idUsuario,
                Codigo = codigo
            };
            _cache.Set(sessionId, entrada, _expiracion);
            _cache.Set(claveAnterior, sessionId, _expiracion);
            return (sessionId, codigo);
        }

        public bool ValidarCodigo(string sessionId, string codigo, out Guid idUsuario)
        {
            idUsuario = Guid.Empty;
            if (!_cache.TryGetValue(sessionId, out CodigoDosFactor? entrada) 
                || entrada == null)
                return false;
            if (entrada.Codigo != codigo)
                return false;
            idUsuario = entrada.IdUsuario;
            _cache.Remove(sessionId);
            _cache.Remove($"2fa_usuario_{idUsuario}");
            return true;
        }

        private class CodigoDosFactor
        {
            public Guid IdUsuario { get; set; }
            public string Codigo { get; set; } = string.Empty;
        }
    }
}
