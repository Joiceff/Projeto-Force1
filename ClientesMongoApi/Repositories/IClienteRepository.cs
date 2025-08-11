using ClientesMongoApi.Models;

namespace ClientesMongoApi.Repositories
{
    public interface IClienteRepository
    {
        List<Cliente> ObterTodos();
        void Adicionar(Cliente cliente);
    }
}
