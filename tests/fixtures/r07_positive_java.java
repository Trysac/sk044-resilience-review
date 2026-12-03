package com.example.pool;

import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class SharedPoolSlowServiceCaller {
    private final ExecutorService pool = Executors.newCachedThreadPool();

    public void invokeSlowService() {
        pool.submit(() -> {});
    }
}
