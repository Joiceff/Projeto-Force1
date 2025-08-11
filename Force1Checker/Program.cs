using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

string BASE_URL       = "https://api.magma-3.com";
string LOGIN_ENDPOINT = "/v2/Auth/Login";

// defina o tipo que quer filtrar (ex.: "computador") e a página inicial (0)
string assetType = Environment.GetEnvironmentVariable("FORCE1_ASSET_TYPE") ?? "computador";
int startPage = int.TryParse(Environment.GetEnvironmentVariable("FORCE1_START_PAGE"), out var p) ? p : 0;

var cred = new {
    Enterprise = "magma3teste",
    Login = "provadev",
    Password = "Provadev@123123"
};

var http = new HttpClient { BaseAddress = new Uri(BASE_URL) };

// 1) LOGIN
Console.WriteLine("Fazendo login...");
var loginResp = await http.PostAsync(LOGIN_ENDPOINT,
    new StringContent(JsonSerializer.Serialize(cred), Encoding.UTF8, "application/json"));
if (!loginResp.IsSuccessStatusCode)
{
    Console.WriteLine($"ERRO LOGIN {(int)loginResp.StatusCode} {loginResp.ReasonPhrase}");
    Console.WriteLine(await loginResp.Content.ReadAsStringAsync());
    return;
}
using var loginStream = await loginResp.Content.ReadAsStreamAsync();
using var loginDoc    = await JsonDocument.ParseAsync(loginStream);
var token = FindToken(loginDoc.RootElement);
if (string.IsNullOrWhiteSpace(token))
{
    Console.WriteLine("Não foi possível localizar o token no retorno de login.");
    Console.WriteLine(loginDoc.RootElement.ToString());
    return;
}
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
Console.WriteLine("Login ok.");

// 2) BUSCA PAGINADA
var todos = new List<Asset>();
const int MAX_PAGES = 1000; // trava de segurança
int page = startPage;
for (int i = 0; i < MAX_PAGES; i++, page++)
{
    var url = $"/v2/Force1/GetAssets?assetType={Uri.EscapeDataString(assetType)}&pagination={page}";
    Console.WriteLine($"Buscando página {page}...");
    var resp = await http.GetAsync(url);
    if (!resp.IsSuccessStatusCode)
    {
        Console.WriteLine($"ERRO ASSETS {(int)resp.StatusCode} {resp.ReasonPhrase}");
        Console.WriteLine(await resp.Content.ReadAsStringAsync());
        break;
    }

    using var s = await resp.Content.ReadAsStreamAsync();
    using var d = await JsonDocument.ParseAsync(s);

    var itens = ParseAssets(d.RootElement).ToList();
    if (itens.Count == 0)
    {
        Console.WriteLine("Sem mais resultados.");
        break;
    }

    todos.AddRange(itens);
}

// 3) (extra) garantir apenas computadores caso o endpoint retorne misto
var somenteComputadores = todos.Where(a =>
    (a.Type ?? "").Equals("Computer", StringComparison.OrdinalIgnoreCase) ||
    (a.Type ?? "").Equals("computador", StringComparison.OrdinalIgnoreCase)
).ToList();

// 4) FILTRO > 60 DIAS SEM COMUNICAÇÃO
var limite = DateTime.UtcNow.AddDays(-60);
var semCom = somenteComputadores
    .Where(c => c.LastCommunicationUtc is DateTime dt && dt < limite)
    .OrderBy(c => c.LastCommunicationUtc)
    .ToList();

if (semCom.Count == 0)
{
    Console.WriteLine("Nenhum computador com >60 dias sem comunicação.");
}
else
{
    Console.WriteLine("Computadores com >60 dias sem comunicação:");
    foreach (var c in semCom)
        Console.WriteLine($"- {(c.Name ?? c.Id) ?? "(sem nome)"} | Última: {c.LastCommunicationUtc:yyyy-MM-dd HH:mm:ss} UTC");
}

// ===== Helpers =====
static string? FindToken(JsonElement root)
{
    foreach (var k in new[] { "token", "accessToken", "jwt", "authToken" })
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(k, out var p) && p.ValueKind == JsonValueKind.String)
            return p.GetString();
    if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var d))
        return FindToken(d);
    return null;
}

static IEnumerable<Asset> ParseAssets(JsonElement root)
{
    // aceita array puro, {items:[]}, {data:[]}, {result:[]}
    IEnumerable<JsonElement> items = root.ValueKind switch
    {
        JsonValueKind.Array => root.EnumerateArray(),
        JsonValueKind.Object when root.TryGetProperty("items", out var arr) && arr.ValueKind == JsonValueKind.Array => arr.EnumerateArray(),
        JsonValueKind.Object when root.TryGetProperty("data", out var arr2) && arr2.ValueKind == JsonValueKind.Array => arr2.EnumerateArray(),
        JsonValueKind.Object when root.TryGetProperty("result", out var arr3) && arr3.ValueKind == JsonValueKind.Array => arr3.EnumerateArray(),
        _ => Array.Empty<JsonElement>()
    };

    foreach (var it in items)
    {
        yield return new Asset
        {
            Id   = GetString(it, "id", "assetId", "_id", "deviceId"),
            Name = GetString(it, "name", "hostname", "computerName"),
            Type = GetString(it, "assetType", "type"),
            LastCommunicationUtc = GetDate(it, "lastCommunication", "lastSeen", "lastSeenAt",
                                              "last_contact_utc", "lastContact", "lastConnectionAt", "LastContact")
        };
    }
}

static string? GetString(JsonElement obj, params string[] keys)
{
    foreach (var k in keys)
        if (obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(k, out var p) && p.ValueKind == JsonValueKind.String)
            return p.GetString();
    return null;
}

static DateTime? GetDate(JsonElement obj, params string[] keys)
{
    foreach (var k in keys)
        if (obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(k, out var p))
        {
            if (p.ValueKind == JsonValueKind.String && DateTime.TryParse(p.GetString(), out var dt))
                return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            if (p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var unix))
                return DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime;
        }
    return null;
}

class Asset
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Type { get; set; }
    public DateTime? LastCommunicationUtc { get; set; }
}
