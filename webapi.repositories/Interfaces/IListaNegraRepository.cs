using webapi.entities.Dtos;

namespace webapi.repositories.Interfaces
{
    public interface IListaNegraRepository
    {
        Task<bool> AgregarAsync(ListaNegraToken token);

        Task<bool> EsListaNegraAsync(string token);

        Task<int> ELimininarTokenExpiradoAsync();
    }
}
