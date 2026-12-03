using System;
using Polly;

namespace SampleApp;

public class NestedCallerService
{
    public void ExecuteNestedRetries()
    {
        var rng = new Random(1);
        var outerClientPolicy = Policy.Handle<Exception>()
            .WaitAndRetry(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(10, 30)));
        var innerServicePolicy = Policy.Handle<Exception>()
            .WaitAndRetry(4, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(10, 30)));

        outerClientPolicy.Execute(() => innerServicePolicy.Execute(() => { }));
    }
}
