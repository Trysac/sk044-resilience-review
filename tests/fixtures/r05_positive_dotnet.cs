using System;
using Polly;

namespace SampleApp;

public class EndlessRetryWorker
{
    public void RunForever()
    {
        var rng = new Random(1);
        var policy = Policy.Handle<Exception>()
            .WaitAndRetryForever(i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(5, 25)));
        policy.Execute(() => { });
    }
}
