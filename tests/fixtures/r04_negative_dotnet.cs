using System;
using Polly;

namespace SampleApp;

public class SingleBoundaryService
{
    public void ExecuteSingleLayer()
    {
        var rng = new Random(1);
        var singlePolicy = Policy.Handle<Exception>()
            .WaitAndRetry(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(10, 30)));
        singlePolicy.Execute(() => { });
    }
}
