using ClientesMongoApi.Models;
using MongoDB.Driver;

namespace ClientesMongoApi.Repositories
{
    public class ClienteRepository : IClienteRepository
    {
        private readonly IMongoCollection<Cliente> _colecao;

        public ClienteRepository(IMongoClient mongoClient, string databaseName = "MinhaBase", string collectionName = "clientes")
        {
            _colecao = mongoClient.GetDatabase(databaseName).GetCollection<Cliente>(collectionName);
        }

        public List<Cliente> ObterTodos() => _colecao.Find(Builders<Cliente>.Filter.Empty).ToList();

        public void Adicionar(Cliente cliente) => _colecao.InsertOne(cliente);
    }
}
