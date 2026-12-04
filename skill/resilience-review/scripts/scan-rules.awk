BEGIN {
    has_timeout = 0
    has_jitter = 0
    r01_line = 0
    r02_line = 0
    sleep_pending = 0
    loop_start = 0
}

{
    line = $0
    sub(/^[ \t]+/, "", line)
    if (line ~ /^\/\// || line ~ /^\/\*/ || line ~ /^\*/) {
        next
    }

    if ($0 ~ /[Tt]imeout/ || $0 ~ /Duration\.of/ || $0 ~ /TimeSpan\.From/) {
        has_timeout = 1
    }

    if ($0 ~ /[Jj]itter/ || $0 ~ /ExponentialRandomBackoff/ || $0 ~ /rand\.Int/ || $0 ~ /Random/) {
        has_jitter = 1
    }

    if (r01_line == 0) {
        if ($0 ~ /new HttpClient\(/ || $0 ~ /AddHttpClient\(/ || $0 ~ /new RestTemplate\(/ || $0 ~ /WebClient\.create\(/ || $0 ~ /WebClient\.builder\(\)/ || $0 ~ /http\.Client\{/ || $0 ~ /http\.Get\(/ || $0 ~ /http\.Post\(/) {
            r01_line = FNR
        }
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
    exit status
}
