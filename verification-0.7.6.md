# Verification · 0.7.6 source candidate

| Scope | Status | Evidence |
| --- | --- | --- |
| 0.7.5 source | PASS | Source files verified against local SHA256SUMS, identical to the GitHub manifest at inspection |
| User's 0.7.5 native plugin load | PASS | Windows x64, BepInEx be.697, Unity 2020.3.33f1 |
| User's managed HTTPS / TLS 1.2 | PASS | Prior Windows results, online revocation, 36 entries, 455 configs |
| User's 0.7.5 native Discovery | FAIL | Alert 90 in certificate handling followed by no HTTP response, notebook, summer and exit |
| Static name comparison | PASS | 13 targeted TLS and request accessor names matched the supplied RecNet.Runtime report. No native implementation bodies available |
| Managed regression | PASS | Existing Checks suite with added effective URL drift, transport exception, same/different simulated verifier objects and failed metadata read. 33/36 directories, retries, stale responses, callback rollback and ticket tests |
| Simulated x64 build | PASS | SDK 6.0.428, local loader libraries and synthetic game proxies augmented with the reported public property shapes. Zero errors and warnings. No simulated DLL distributed |
| Install and evidence scripts | PASS | PowerShell Core 7.4.13 on Linux, isolated fixture. Empty file refusal, fresh install, backup, debug option, retention of existing settings, class correlation and redaction. No genuine game installation touched |
| Windows PowerShell, genuine IL2CPP build and 0.7.6 load | BLOCKED | No Windows client or genuine proxy files available here. Reports cannot replace assemblies |
| Native verifier class, private CA support, HTTPS acceptance and negative certificates | BLOCKED | Require native execution. Existing policy retained. No private CA integration claimed |
| Native Discovery, 36-service publication and RecNet startup | BLOCKED | Requires successful native handshake and actual requests |
| Account, profile, Luxon, game interface and multiplayer | NOT TESTED | Native prerequisites outstanding |
| Repeated managed TLS and backend matrices | NOT TESTED | Prior results retained in older reports. No backend or managed TLS changes |

Run the regression with `dotnet run --project tests/Checks.csproj`. Use NATIVE-TESTING.md for the authorized game run. No automatic release or remote write.
