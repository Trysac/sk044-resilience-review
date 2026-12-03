package com.example.payment;

import java.time.Duration;
import io.github.resilience4j.circuitbreaker.CircuitBreakerConfig;

public class ResilientPaymentGateway {
    public CircuitBreakerConfig configureCriticalPaymentBreaker() {
        return CircuitBreakerConfig.custom()
            .failureRateThreshold(50)
            .waitDurationInOpenState(Duration.ofSeconds(30))
            .build();
    }
}
