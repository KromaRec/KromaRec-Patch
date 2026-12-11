# Verification · 2026-12-11

| Result | Scope |
| --- | --- |
| PASS | .NET 6.0.428 managed tests including early routing, direct internal requests, callback cancellation, stale responses, session and Photon checks. Both BepInEx example configs parsed. LoaderApi compiled all plugin sources with real loader APIs and simulated game types. Cecil accepted fixture signatures and rejected malformed hooks. |
| PASS | PowerShell path harness from outside the project with real config parsing, sibling, nested, explicit override and missing client. Verified quoted rebuild target retained. |
| PASS | Disposable KromaRec 0.10.5 and 0.10.6 Linux servers. Directory, signup, profile, connection info and account switch passed. No blocking contract mismatch observed on these routes. |
| PASS | Both servers behind a local HTTPS proxy with temporary trust. Default and TLS 1.2 preflight, service certificates, startup routes, wrong host and untrusted chain rejection. |
| PASS | Luxon 1.5 encrypted wire probe with 0.10.6, handoffs, reconnect, revocation and 900 event deliveries. |
| PASS | Installer staging with marker DLL, both manifest modes and 225 payload checks. Launcher 16 regular tests plus local validation and live backend test. Windows GNU launcher development cross-build. |
| PASS | Source ZIP extracted cleanly with matching inventory and SHA256SUMS. |
| BLOCKED | No genuine local game Interop or Windows game session here. Production DLL, native TLS, Harmony registration, Steam and OpenVR startup, telemetry readback, Inno execution and gameplay await Windows testing. |
| NOT TESTED | Native CPU and memory. No game runtime performance claim. |

The developer's successful DLL build and load apply to 0.5.2. See DEVELOPMENT-HANDOFF.md for the original digest. The new source archive contains no game binaries.
