using System.Net.Http;

namespace SampleApp;

public class CatalogClient
{
    private readonly HttpClient _http = new HttpClient();

    public string Fetch()
    {
        return _http.GetStringAsync("https://api.example.com/items").GetAwaiter().GetResult();
    }
}
