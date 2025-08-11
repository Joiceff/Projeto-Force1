using System.Net.Http.Json;
using Azure.Identity;
using Microsoft.Graph;
using DocuSign.eSign.Api;
using DocuSign.eSign.Client;

Console.WriteLine("Integrations SDK Demo");
Console.WriteLine("Forneça credenciais via env vars.");
Console.WriteLine("GRAPH_TENANT_ID, GRAPH_CLIENT_ID, GRAPH_CLIENT_SECRET, GRAPH_USER_ID");
Console.WriteLine("DOCUSIGN_BASE_PATH, DOCUSIGN_ACCESS_TOKEN, DOCUSIGN_ACCOUNT_ID");
Console.WriteLine("GOOGLE_API_KEY");

if (Environment.GetEnvironmentVariable("GRAPH_TENANT_ID") is { } tenantId &&
    Environment.GetEnvironmentVariable("GRAPH_CLIENT_ID") is { } clientId &&
    Environment.GetEnvironmentVariable("GRAPH_CLIENT_SECRET") is { } clientSecret &&
    Environment.GetEnvironmentVariable("GRAPH_USER_ID") is { } graphUserId)
{
    var cred = new ClientSecretCredential(tenantId, clientId, clientSecret);
    var graph = new GraphServiceClient(cred);
    var me = await graph.Users[graphUserId].GetAsync();
    Console.WriteLine("Graph OK - usuário: " + (me?.UserPrincipalName ?? "(sem UPN)"));
}

if (Environment.GetEnvironmentVariable("DOCUSIGN_BASE_PATH") is { } basePath &&
    Environment.GetEnvironmentVariable("DOCUSIGN_ACCESS_TOKEN") is { } dsToken &&
    Environment.GetEnvironmentVariable("DOCUSIGN_ACCOUNT_ID") is { } accountId)
{
    var cfg = new Configuration(new ApiClient(basePath));
    cfg.AddDefaultHeader("Authorization", "Bearer " + dsToken);
    var api = new EnvelopesApi(cfg);
    try
    {
        var opts = new EnvelopesApi.ListStatusChangesOptions();
        opts.fromDate = DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd");
        var res = api.ListStatusChanges(accountId, opts);
        Console.WriteLine("DocuSign OK - envelopes retornados: " + (res?.Envelopes?.Count ?? 0));
    }
    catch (Exception ex)
    {
        Console.WriteLine("DocuSign respondeu (ok p/ demo): " + ex.Message);
    }
}

if (Environment.GetEnvironmentVariable("GOOGLE_API_KEY") is { } gkey)
{
    var http = new HttpClient { BaseAddress = new Uri("https://maps.googleapis.com") };
    var url = "/maps/api/geocode/json?address=" + Uri.EscapeDataString("Av. Paulista, 1000, São Paulo") + "&key=" + gkey;
    var geo = await http.GetFromJsonAsync<dynamic>(url);
    Console.WriteLine("Google status: " + (geo?.status ?? "sem status"));
}

Console.WriteLine("Fim.");
