using ClientesMongoApi.Models;
using ClientesMongoApi.Repositories;
using MongoDB.Driver;

var b = WebApplication.CreateBuilder(args);
var conn = b.Configuration["Mongo:ConnectionString"] ?? "mongodb://localhost:27017";
var db   = b.Configuration["Mongo:Database"] ?? "MinhaBase";

b.Services.AddSingleton<IMongoClient>(_ => new MongoClient(conn));
b.Services.AddSingleton<IClienteRepository>(sp => new ClienteRepository(sp.GetRequiredService<IMongoClient>(), db, "clientes"));
b.Services.AddEndpointsApiExplorer();
b.Services.AddSwaggerGen();

var app = b.Build();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/clientes", (IClienteRepository repo) => Results.Ok(repo.ObterTodos()));
app.MapPost("/clientes", (IClienteRepository repo, Cliente c) => { repo.Adicionar(c); return Results.Created($"/clientes/{c.Id}", c); });

app.Run();
