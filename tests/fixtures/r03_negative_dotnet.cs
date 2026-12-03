using System;
using System.Net.Http;
using System.Threading.Tasks;
using Polly;

namespace SampleApp;

public class SafeChargeClient
{
    public async Task ChargeWithKeyAsync(HttpClient client, string operationId)
    {
        client.Timeout = TimeSpan.FromSeconds(5);
        var rng = new Random(1);
        var policy = Policy.Handle<HttpRequestException>()
            .WaitAndRetryAsync(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(10, 40)));
        await policy.ExecuteAsync(async () =>
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/charges");
            req.Headers.Add("Idempotency-Key", operationId);
            await client.SendAsync(req);
        });
    }
}
