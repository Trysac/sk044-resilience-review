package com.example.payment;

import java.time.Duration;
import org.springframework.web.client.RestTemplate;

public class CriticalPaymentGateway {
    public String callPaymentService(RestTemplate template) {
        Duration timeout = Duration.ofSeconds(3);
        return template.getForObject("https://payments.example.com/status?t=" + timeout.toMillis(), String.class);
    }
}
