using System.Net.Http;
using Newtonsoft.Json;

Console.WriteLine("Demo CorrecoesApiConsumer - chamando método corrigido (se disponível).");

var svc = new ApiService();
try
{
    var lista = await svc.PegaAtivosAsync("cidade-demo");
    Console.WriteLine($"Recebidos {lista.Count} itens.");
}
catch (Exception ex)
{
    Console.WriteLine("Falha ao consumir API (é normal se o endpoint exigir auth): " + ex.Message);
}

public class Ativo
{
    public string? Id { get; set; }
    public string? Nome { get; set; }
}

public class ApiService
{
    private static readonly HttpClient _http = new HttpClient
    {
        BaseAddress = new Uri("https://api.magma-3.com")
    };

    public async Task<List<Ativo>> PegaAtivosAsync(string cidade, CancellationToken ct = default)
    {
        var url = "/v2/Force1/GetAssets"; // ajuste conforme doc (e auth)
        var resp = await _http.GetAsync(url, ct);

        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Erro HTTP {(int)resp.StatusCode}: {err}");
        }

        var json = await resp.Content.ReadAsStringAsync(ct);
        var lista = JsonConvert.DeserializeObject<List<Ativo>>(json) ?? new();
        return lista;
    }
}
