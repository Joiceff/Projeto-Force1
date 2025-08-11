using ApiProdutos.Models;
using Microsoft.AspNetCore.Mvc;

namespace ApiProdutos.Controllers;

[ApiController]
[Route("[controller]")]
public class ProdutosController : ControllerBase
{
    private static readonly List<Produto> _db = new()
    {
        new Produto { Id = 1, Nome = "Teclado", Preco = 150m },
        new Produto { Id = 2, Nome = "Mouse",   Preco = 89.90m }
    };

    [HttpGet]
    public ActionResult<IEnumerable<Produto>> Get() => Ok(_db);

    [HttpPost]
    public ActionResult<Produto> Post([FromBody] Produto produto)
    {
        if (produto is null) return BadRequest();
        produto.Id = _db.Any() ? _db.Max(p => p.Id) + 1 : 1;
        _db.Add(produto);
        return CreatedAtAction(nameof(GetById), new { id = produto.Id }, produto);
    }

    [HttpGet("{id:int}")]
    public ActionResult<Produto> GetById(int id)
        => _db.FirstOrDefault(p => p.Id == id) is { } p ? Ok(p) : NotFound();
}
