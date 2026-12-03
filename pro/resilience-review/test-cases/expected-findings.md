# Curated Verification Test Cases

## Case 1: Missing Timeout on `HttpClient` (`SK044-R01`)

```csharp
using System.Net.Http;
public class Case1 { private readonly HttpClient _c = new HttpClient(); }
```

- **Expected Finding**: `SK044-R01` at line 2.

## Case 2: Fixed Sleep Loop (`SK044-R02`)

```java
public class Case2 {
    public void run() throws InterruptedException {
        for (int i = 0; i < 3; i++) { Thread.sleep(1000); }
    }
}
```

- **Expected Finding**: `SK044-R02` at line 3.

## Case 3: Retried POST Without Idempotency Key (`SK044-R03`)

```csharp
using System;
using System.Net.Http;
using Polly;
public class Case3 {
    public void Run(HttpClient c, HttpContent body) {
        c.Timeout = TimeSpan.FromSeconds(5);
        var rng = new Random(1);
        var p = Policy.Handle<Exception>().WaitAndRetryAsync(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 100 + rng.Next(1, 20)));
        p.ExecuteAsync(() => c.PostAsync("https://api.example.com/orders", body));
    }
}
```

- **Expected Finding**: `SK044-R03` at line 9.

## Case 4: Go `http.Client{Timeout}` (`No Finding`)

```go
package main
import ("net/http"; "time")
func ok() *http.Client { return &http.Client{Timeout: 5 * time.Second} }
```

- **Expected Finding**: None (exit code `0`).
