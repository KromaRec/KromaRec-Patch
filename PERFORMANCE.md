# Discovery cost

An identical Release harness on Linux x86-64 with .NET SDK 6.0.428 parsed config/local-services.json from the same byte array. Each version had a warm-up batch and seven timed batches. The table gives medians. GC.GetAllocatedBytesForCurrentThread measures cumulative allocations on the calling thread.

| Parser | Time for 2,000 maps | Bytes allocated per map |
|---|---:|---:|
| 0.5.9 StartupTrace | 98.481 ms | 25,008 |
| 0.6.0 ServiceDirectory | 13.757 ms | 1,304 |

The new reader uses a bit for each required key and compares local origins against precomputed strings. It reuses two immutable local snapshots. Allocations dropped 94.8% in this workload. Static initialization, first-use memory, network I/O, native copies, TLS and game time are excluded. There is no measured game FPS, working set or startup time. Discovery normally runs infrequently.

Reproduce from the source root with `python3 tests/compare_performance.py ../prev59` where prev59 contains the unmodified extracted 0.5.9 sources. Results vary by host. The helper is independent of the production project.
