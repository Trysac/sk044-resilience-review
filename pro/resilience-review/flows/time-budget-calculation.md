# Time Budget and Retry Amplification Calculation

## 1. Retry Amplification Formula

Given $L$ sequential layers where layer $i$ configures $R_i$ retries (so $1 + R_i$ total tries):

$$\text{Total Attempts} = \prod_{i=1}^{L} (1 + R_i)$$

- **Example**: Client retries 3 times ($1+3=4$) calling a Service that retries 3 times ($1+3=4$).
- **Amplification**: $4 \times 4 = 16$ calls per incoming request.
- **Target**: $\text{Total Attempts} \le 4$ by retrying at a single layer.

## 2. Worst-Case Latency Budget

For a single layer with $R$ retries, per-attempt timeout $T_a$, base delay $B$, factor $2$, and max jitter $J$:

$$T_{\text{total}} = (1 + R) \times T_a + \sum_{k=1}^{R} (B \cdot 2^{k-1} + J)$$

- **Example**: $R = 3$, $T_a = 1500\text{ ms}$, $B = 200\text{ ms}$, $J = 100\text{ ms}$:
  - Attempt time: $4 \times 1500\text{ ms} = 6000\text{ ms}$.
  - Backoff time: $(200+100) + (400+100) + (800+100) = 1700\text{ ms}$.
  - Minimum outer `HttpClient.Timeout`: $7700\text{ ms}$ (round to $8000\text{ ms}$).
