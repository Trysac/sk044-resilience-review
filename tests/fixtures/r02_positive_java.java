package com.example.client;

public class OrderSender {
    public void sendWithFixedSleep() throws InterruptedException {
        for (int i = 0; i < 3; i++) {
            Thread.sleep(1000);
        }
    }
}
