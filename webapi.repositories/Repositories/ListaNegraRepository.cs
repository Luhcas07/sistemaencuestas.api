using webapi.entities.Dtos;
using webapi.repositories.Interfaces;

namespace webapi.repositories.Repositories
{
    public class ListaNegraRepository : IListaNegraRepository
    {
        private readonly List<ListaNegraToken> _blacklistedTokens = new List<ListaNegraToken>();
        private readonly object _lock = new object();

        public Task<bool> AgregarAsync(ListaNegraToken token)
        {
            lock (_lock)
            {
                _blacklistedTokens.Add(token);
            }
            return Task.FromResult(true);
        }

        public Task<int> ELimininarTokenExpiradoAsync()
        {
            lock (_lock)
            {
                var expiredCount = _blacklistedTokens.RemoveAll(t => t.FechaExpiracion <= DateTime.UtcNow);
                return Task.FromResult(expiredCount);
            }
        }

        public Task<bool> EsListaNegraAsync(string token)
        {
            lock (_lock)
            {
                var isBlacklisted = _blacklistedTokens.Any(t => t.Token == token && t.FechaExpiracion > DateTime.UtcNow);
                return Task.FromResult(isBlacklisted);
            }
        }
    }
}
