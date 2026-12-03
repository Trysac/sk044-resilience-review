using System;
using System.Net;
using System.Net.Http;
using Polly;

namespace SampleApp;

public class BadRetryFilter
{
    public IAsyncPolicy<HttpResponseMessage> CreateFilter()
    {
        var rng = new Random(1);
        return Policy
            .HandleResult<HttpResponseMessage>(response => !response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.BadRequest)
            .WaitAndRetryAsync(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(10, 40)));
    }
}
