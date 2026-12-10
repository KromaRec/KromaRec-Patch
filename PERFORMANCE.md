# Performance comparison • 2026-12-07

Linux x86-64, .NET SDK 6.0.428, Release, same worker and managed fixtures. tests/compare_performance.py injects only the matching measurement block into a temporary copy of 0.5.1. The 0.5.2 production optimization checks whether a callback is still eligible before decoding its body. It repeats the generation check at commit to protect concurrent session changes.

| Median of five observations | 0.5.1 | 0.5.2 |
| --- | ---: | ---: |
| 10,000 superseded ticket callbacks, milliseconds | 87.682 | 0.597 |
| Response bodies decoded in the batch | 10,000 | 0 |
| Managed bytes allocated on the measured thread during the batch | 30,160,000 | 0 |
| 1,000,000 uncontended valid cache reads, milliseconds | 15.59 | 15.41 |
| Managed bytes during cache reads | 0 | 0 |

The intentionally extreme callback test pre-creates the requests and response fixture, invalidates the entire batch and times only completion. One warm-up batch precedes the five samples. Every original callback had to run and the cache had to stay empty. Valid reads used 10,000 warm-up iterations and a fixed clock value. The small valid-read difference is within likely timing noise. Neither test measures normal gameplay, network latency, retained memory or IL2CPP allocations.

The musl backend smoke run used 3,544 KiB idle RSS and 6,524 KiB with 100 warm keep-alives. During ten-peer wire tests, musl backend and Luxon measured 3,960 and 5,120 KiB RSS with 900 deliveries in 10.423 seconds. The glibc run measured 24,700 and 5,192 KiB with 900 deliveries in 10.290 seconds. These counters belong to the server processes.

The patch adds no polling, worker or new package. Launcher uses on-demand operations and a bounded optional launch wait. Local folder detection skips the Steam fallback when it finds a complete local candidate. Source embedding removes the duplicate distribution tree. An identical DLL repair avoids replacing the plugin file. Native CPU, RAM, disk activity and frame times are NOT TESTED.

Run python3 tests/compare_performance.py /path/to/extracted-0.5.1 with the pinned SDK in PATH.
