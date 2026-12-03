BEGIN {
    has_timeout = 0
    has_jitter = 0
    has_retry = 0
    has_idempotency = 0
    has_cb = 0
    has_bulkhead = 0
    has_deadline = 0
    excludes_4xx = 0
    retry_defs = 0
    r01_line = 0
    r02_line = 0
    r03_line = 0
    r04_line = 0
    r05_line = 0
    r06_line = 0
    r07_line = 0
    r08_line = 0
    sleep_pending = 0
    loop_start = 0
}

{
    line = $0
    sub(/^[ \t]+/, "", line)
    if (line ~ /^\/\// || line ~ /^\/\*/ || line ~ /^\*/) {
        next
    }

    if ($0 ~ /[Tt]imeout/ || $0 ~ /Duration\.of/ || $0 ~ /TimeSpan\.From/) has_timeout = 1
    if ($0 ~ /[Jj]itter/ || $0 ~ /ExponentialRandomBackoff/ || $0 ~ /rand\.Int/ || $0 ~ /Random/) has_jitter = 1
    if ($0 ~ /[Ii]dempotency-[Kk]ey/ || $0 ~ /[Ii]dempotency[Kk]ey/ || $0 ~ /idempotent/) has_idempotency = 1
    if ($0 ~ /[Cc]ircuit[Bb]reaker/ || $0 ~ /gobreaker/) has_cb = 1
    if ($0 ~ /[Bb]ulkhead/ || $0 ~ /SemaphoreSlim/ || $0 ~ /MaxConnectionsPerServer/ || $0 ~ /MaxConnsPerHost/) has_bulkhead = 1
    if ($0 ~ /CancelAfter\(/ || $0 ~ /WithTimeout\(/ || $0 ~ /TimeLimiter/) has_deadline = 1
    if ($0 ~ />= 500/ || $0 ~ /HandleTransientHttpError/ || $0 ~ /!= 400/) excludes_4xx = 1

    if ($0 ~ /WaitAndRetry/ || $0 ~ /maxAttempts/ || $0 ~ /MaxRetries/) {
        retry_defs++
        has_retry = 1
        if (r04_line == 0) r04_line = FNR
    }

    if ($0 ~ /[Rr]etry/ || $0 ~ /Thread\.[Ss]leep/ || $0 ~ /Task\.Delay/ || $0 ~ /time\.Sleep/) {
        has_retry = 1
    }

    if (r01_line == 0 && ($0 ~ /new HttpClient\(/ || $0 ~ /AddHttpClient\(/ || $0 ~ /new RestTemplate\(/ || $0 ~ /WebClient\.create\(/ || $0 ~ /http\.Client\{/ || $0 ~ /http\.Get\(/)) {
        r01_line = FNR
    }

    if (r02_line == 0) {
        if ($0 ~ /\.Retry\(/ || $0 ~ /\.RetryAsync\(/ || $0 ~ /WaitAndRetry/ || $0 ~ /RetryConfig\.custom\(\)/) {
            r02_line = FNR
        }
        if ($0 ~ /for[ \t]*\(/ || $0 ~ /for[ \t]+[a-z0-9_]+[ \t]*:=/) {
            loop_start = FNR
            sleep_pending = 8
        }
        if (sleep_pending > 0) {
            if ($0 ~ /Thread\.[Ss]leep/ || $0 ~ /Task\.Delay/ || $0 ~ /time\.Sleep/) {
                r02_line = loop_start
                sleep_pending = 0
            } else {
                sleep_pending--
            }
        }
    }

    if (r03_line == 0 && ($0 ~ /PostAsync\(/ || $0 ~ /HttpMethod\.Post/ || $0 ~ /postForObject\(/ || $0 ~ /http\.Post\(/)) {
        r03_line = FNR
    }

    if (r05_line == 0 && ($0 ~ /RetryForever/ || $0 ~ /while[ \t]*\(true\)/ || $0 ~ /Integer\.MAX_VALUE/ || $0 ~ /int\.MaxValue/)) {
        r05_line = FNR
    }

    if (r06_line == 0 && ($0 ~ /[Cc]ritical/ || $0 ~ /[Pp]ayment/ || $0 ~ /[Bb]illing/ || $0 ~ /[Cc]heckout/)) {
        r06_line = FNR
    }

    if (r07_line == 0 && ($0 ~ /[Ss]hared[Pp]ool/ || $0 ~ /[Ss]low[Ss]ervice/ || $0 ~ /newCachedThreadPool\(/)) {
        r07_line = FNR
    }

    if (r08_line == 0 && ($0 ~ /!response\.IsSuccessStatusCode/ || $0 ~ /StatusCode >= 400/ || $0 ~ /BadRequest/ || $0 ~ /NotFound/)) {
        r08_line = FNR
    }
}

END {
    status = 0
    if (r01_line > 0 && has_timeout == 0) {
        printf "%s:%d: SK044-R01 Remote call or client lacks an explicit timeout.\n", FILENAME, r01_line
        status = 1
    }
    if (r02_line > 0 && has_jitter == 0) {
        printf "%s:%d: SK044-R02 Retry policy or loop lacks exponential backoff and jitter.\n", FILENAME, r02_line
        status = 1
    }
    if (r03_line > 0 && has_retry == 1 && has_idempotency == 0) {
        printf "%s:%d: SK044-R03 Retrying non-idempotent POST without Idempotency-Key.\n", FILENAME, r03_line
        status = 1
    }
    if (retry_defs >= 2 && r04_line > 0) {
        printf "%s:%d: SK044-R04 Nested retries across layers cause retry amplification.\n", FILENAME, r04_line
        status = 1
    }
    if (r05_line > 0 && has_deadline == 0) {
        printf "%s:%d: SK044-R05 Unbounded retry without attempt cap or total time budget.\n", FILENAME, r05_line
        status = 1
    }
    if (r06_line > 0 && has_cb == 0) {
        printf "%s:%d: SK044-R06 Critical dependency lacks a circuit breaker.\n", FILENAME, r06_line
        status = 1
    }
    if (r07_line > 0 && has_bulkhead == 0) {
        printf "%s:%d: SK044-R07 Shared pool calling slow dependency without bulkhead.\n", FILENAME, r07_line
        status = 1
    }
    if (r08_line > 0 && has_retry == 1 && excludes_4xx == 0) {
        printf "%s:%d: SK044-R08 Retrying non-transient 4xx client errors.\n", FILENAME, r08_line
        status = 1
    }
    exit status
}
