# .NET (HttpClient + Polly) — Before and After

## Before (Triggers SK044-R01, R02, R03, R06, R08)

```csharp
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Polly;

public class PaymentGatewayClient
{
    private readonly HttpClient _http = new HttpClient();

    public async Task<HttpResponseMessage> ChargeCriticalPaymentAsync(HttpContent content)
    {
        var policy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .WaitAndRetryAsync(3, _ => TimeSpan.FromSeconds(1));

        return await policy.ExecuteAsync(() =>
            _http.PostAsync("https://payments.example.com/v1/charges", content));
    }
}
```

## After (Compliant with SK044-R01 through R08)

```csharp
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Polly;
using Polly.Extensions.Http;

public class PaymentGatewayClient
{
    private readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };

    public async Task<HttpResponseMessage> ChargeCriticalPaymentAsync(HttpContent content, string idempotencyKey)
    {
        var rng = new Random(42);
        var retry = HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(r => (int)r.StatusCode >= 500 || r.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(3, attempt =>
                TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * 200 + rng.Next(0, 100)));

        var breaker = HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));

        var bulkhead = Policy.BulkheadAsync<HttpResponseMessage>(maxParallelization: 20, maxQueuingActions: 10);

        var wrap = Policy.WrapAsync(bulkhead, breaker, retry);
        return await wrap.ExecuteAsync(async () =>
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://payments.example.com/v1/charges")
            {
                Content = content
            };
            req.Headers.Add("Idempotency-Key", idempotencyKey);
            return await _http.SendAsync(req);
        });
    }
}
```
