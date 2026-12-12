# Verification · 0.5.4 · 2026-12-11

| Result | Scope |
| --- | --- |
| PASS | SDK 6.0.428, managed protocol, session races, routing, telemetry retry, Cecil fixture signatures, full C# compilation with real loader APIs and simulated game APIs. Both BepInEx configs parsed including the LAN host. |
| PASS | Sibling and nested layouts, custom and missing client paths from a different working directory in the isolated PowerShell path harness. |
| PASS | Disposable KromaRec 0.10.5 and 0.10.6 Linux servers, discovery, account switch, signup, profile and connection info. No blocking contract difference observed in this subset. |
| PASS | Each backend behind a local proxy with a private test CA and distinct server certificate. Normal TLS and forced TLS 1.2, all 33 advertised service authorities in TLS 1.2 mode, negative trust and hostname cases. Schannel command and log correlation tested using a curl fixture. |
| PASS | Luxon 1.5 encrypted wire probe with 0.10.6, handoffs, rejoin, eviction, 900 deliveries and denial tests. |
| PASS | Installer staging and 225 payload checks with marker assembly. Launcher standard Rust tests, live profile test and Windows GNU cross-build. ZIP extraction and SHA256SUMS verification. |
| BLOCKED | No genuine local game Interop or Windows game session. No production DLL. Actual Schannel, native BestHTTP trust, installer execution, startup, telemetry and gameplay require native verification. |
| NOT TESTED | Public Internet certificate deployment and actual LAN endpoints. Native resource use. |

The 0.5.3 game log confirms routing followed by certificate-stage failure. These tests establish no native TLS fix. Run tests/ProtocolChecks.csproj, tests/backend104.py with the backend directory, tests/preflight104.py with its binary, tests/schannel_cli.py on Linux, and tools/encrypted_luxon_probe.py with the 0.10.6 directory to reproduce the targeted checks.
## EU correction

PASS managed regression, both examples, launcher and installer default checks, live backend account switching and encrypted Luxon loopback with eu. Used existing 0.10.6 binary with explicit region. Offline Rust rebuild blocked by missing argon2 dependency. Compiled fallback, CloudRegion override and physical LAN pending.
