using System;
using System.Net.Http;
using System.Threading.Tasks;
using Polly;

namespace SampleApp;

public class ChargeClient
{
    public async Task ChargeAsync(HttpClient client, HttpContent payload)
    {
        var rng = new Random(1);
        var policy = Policy.Handle<HttpRequestException>()
            .WaitAndRetryAsync(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(10, 40)));
        await policy.ExecuteAsync(() => client.PostAsync("https://api.example.com/charges", payload));
    }
}
