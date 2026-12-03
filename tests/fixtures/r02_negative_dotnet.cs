using System;
using Polly;

namespace SampleApp;

public static class Policies
{
    public static IAsyncPolicy CreatePolicy()
    {
        var rng = new Random(42);
        return Policy
            .Handle<Exception>()
            .WaitAndRetryAsync(3, attempt => TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * 100 + rng.Next(0, 50)));
    }
}
