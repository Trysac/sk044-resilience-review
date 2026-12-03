# Java (Resilience4j + Spring) — Before and After

## Before (Triggers SK044-R01, R02, R06, R07)

```java
package com.example.billing;

import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import org.springframework.web.client.RestTemplate;

public class BillingSlowServiceClient {
    private final RestTemplate restTemplate = new RestTemplate();
    private final ExecutorService sharedPool = Executors.newCachedThreadPool();

    public String fetchCriticalBillingStatus() throws InterruptedException {
        for (int i = 0; i < 3; i++) {
            Thread.sleep(500);
        }
        return restTemplate.getForObject("https://billing.example.com/status", String.class);
    }
}
```

## After (Compliant with SK044-R01 through R08)

```java
package com.example.billing;

import java.time.Duration;
import io.github.resilience4j.bulkhead.BulkheadConfig;
import io.github.resilience4j.circuitbreaker.CircuitBreakerConfig;
import io.github.resilience4j.core.IntervalFunction;
import io.github.resilience4j.retry.RetryConfig;

public class BillingSlowServiceClient {
    public RetryConfig buildRetryConfig() {
        return RetryConfig.custom()
            .maxAttempts(3)
            .intervalFunction(IntervalFunction.ofExponentialRandomBackoff(Duration.ofMillis(200), 2.0, 0.5))
            .build();
    }

    public CircuitBreakerConfig buildCriticalBreaker() {
        return CircuitBreakerConfig.custom()
            .failureRateThreshold(50.0f)
            .waitDurationInOpenState(Duration.ofSeconds(30))
            .build();
    }

    public BulkheadConfig buildSlowServiceBulkhead() {
        return BulkheadConfig.custom()
            .maxConcurrentCalls(20)
            .maxWaitDuration(Duration.ofMillis(100))
            .build();
    }
}
```
