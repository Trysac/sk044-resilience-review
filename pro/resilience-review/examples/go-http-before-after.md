# Go (`net/http` + `gobreaker`) — Before and After

## Before (Triggers SK044-R01, R02)

```go
package client

import (
	"net/http"
	"time"
)

func FetchCatalog() (*http.Response, error) {
	cli := &http.Client{}
	var resp *http.Response
	var err error
	for i := 0; i < 3; i++ {
		resp, err = cli.Get("https://catalog.example.com/items")
		if err == nil {
			return resp, nil
		}
		time.Sleep(500 * time.Millisecond)
	}
	return resp, err
}
```

## After (Compliant with SK044-R01 through R08)

```go
package client

import (
	"math"
	"math/rand"
	"net/http"
	"time"
)

func FetchCatalogResilient() (*http.Response, error) {
	transport := &http.Transport{MaxConnsPerHost: 20}
	cli := &http.Client{
		Timeout:   5 * time.Second,
		Transport: transport,
	}
	var resp *http.Response
	var err error
	for i := 0; i < 3; i++ {
		resp, err = cli.Get("https://catalog.example.com/items")
		if err == nil && resp.StatusCode < 500 {
			return resp, nil
		}
		backoff := time.Duration(math.Pow(2, float64(i))*200) * time.Millisecond
		jitter := time.Duration(rand.Intn(80)) * time.Millisecond
		time.Sleep(backoff + jitter)
	}
	return resp, err
}
```
