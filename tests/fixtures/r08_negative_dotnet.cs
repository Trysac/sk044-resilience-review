using System;
using System.Net;
using System.Net.Http;
using Polly;
using Polly.Extensions.Http;

namespace SampleApp;

public class TransientRetryFilter
{
    public IAsyncPolicy<HttpResponseMessage> CreateFilter()
    {
        var rng = new Random(1);
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => (int)msg.StatusCode >= 500 || msg.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(10, 40)));
    }
}
