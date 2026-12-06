# Measurements • 2026-12-06

Linux x86-64, SDK 6.0.428, .NET runtime 6.0.36, Release. These are individual observations on a shared host.

| Workload | Result |
| --- | --- |
| 10,000 warm-up reads followed by 1,000,000 uncontended valid ticket reads at fixed time | 15.42 ms elapsed and 0 managed bytes allocated on the measuring thread |
| Standalone 0.10.5 musl backend smoke | 3,488 KiB idle RSS, 6,464 KiB warm with 100 keep-alives |
| Musl backend and Luxon, ten simulated peers | 900 deliveries in 10.786 s, respective RSS 3,784 and 5,116 KiB, CPU time 0.010 and 0.030 s |
| glibc backend and Luxon, ten simulated peers | 900 deliveries in 10.545 s, respective RSS 24,436 and 5,116 KiB, CPU time 0.000 and 0.030 s |

Read timing uses Stopwatch and GC.GetAllocatedBytesForCurrentThread. It excludes parsing, clock calls, reflection, callbacks and all game allocations. The wire harness samples Linux process counters at limited resolution. A recorded zero can be below the sampling interval. Delivery totals belong to server traffic. Native client CPU, RAM, GPU, frame time and leak behavior are NOT TESTED.

Hook processing avoids creating a callback closure on unrelated traffic. The existing directory and ticket size limits apply before response text decoding. Debug logging defaults off. See verification-0.5.1.md for reproduction.
