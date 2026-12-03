using System;
using System.Threading;
using Polly;

namespace SampleApp;

public class BoundedRetryWorker
{
    public void RunBounded()
    {
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(10));
        var rng = new Random(1);
        var policy = Policy.Handle<Exception>()
            .WaitAndRetry(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(5, 25)));
        policy.Execute(() => { });
    }
}
