package com.example.pool;

import java.time.Duration;
import io.github.resilience4j.bulkhead.BulkheadConfig;

public class IsolatedSlowServiceCaller {
    public BulkheadConfig configureBulkheadForSlowService() {
        return BulkheadConfig.custom()
            .maxConcurrentCalls(15)
            .maxWaitDuration(Duration.ofMillis(100))
            .build();
    }
}
