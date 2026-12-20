# Verification · 0.7.5

Linux x64 with .NET SDK 6.0.428 and PowerShell 7.4.13. Source candidate only.

| Scope | Status | Evidence |
| --- | --- | --- |
| 0.7.4 source integrity | PASS | Local manifest and listed files verified. GitHub main still listed 0.7.3. |
| Previous native HTTPS | FAIL | 0.7.3 alert 90 at certificate processing before HTTP. Native 0.7.4 results unavailable. |
| Managed regression | PASS | Existing Checks project, both service counts, origin validation, callback ordering, rollback and simulated ticket binding. Debug disabled produced no probe reads. Throwing getter, missing properties, fake native type, redaction and duplicate completion exercised. |
| Simulated x64 compilation | PASS | build.ps1 with -InspectRecNet on a path with spaces. Substitute game proxies. Zero compiler errors or warnings. |
| Evidence collection | PASS | Artificial verifier interface and signature-only candidate, synthetic logs with sensitive markers, and prior Unity excerpts. Tested under PowerShell Core on Linux. |
| Windows PowerShell, genuine IL2CPP compile and game load | BLOCKED | No genuine game directory, generated proxies or Windows runtime. No production DLL. |
| Native TLS positive and negative checks | BLOCKED | Need actual client acceptance, then isolated unknown issuer, name mismatch, expired and revoked cases with no HTTP on rejection. No changes to production PKI. |
| Native Discovery, service publication and API startup | BLOCKED | Need matching server receipt and in-game acceptance. |
| Native account, profile, NameServer, Master, Game, room and two-client synchronization | NOT TESTED | Startup prerequisite remains open. |
| Full managed TLS matrix and backend suites | NOT TESTED | Unchanged from 0.7.4. Earlier results are in verification-0.7.4.md. |

Reproduce managed coverage with `dotnet run --project tests/Checks.csproj`. Use NATIVE-TESTING.md for the single native run. The acceptance criterion remains unmet.
