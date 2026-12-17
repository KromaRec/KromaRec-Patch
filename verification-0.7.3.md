# Verification report · 2026-12-17

PASS applies to the exact environment and scope listed. FAIL records a failed observation. BLOCKED means a required dependency was unavailable. NOT TESTED means no run is claimed.

| Scope | Status | Evidence |
| --- | --- | --- |
| 0.7.2 native loading and HTTP discovery | PASS | Developer run, 36 entries, HTTP 8080 factory input agreed with managed origin |
| 0.7.2 native HTTP request construction | FAIL | Four invalid-scheme errors, notebook |
| 0.7.2 native HTTPS | FAIL | Port 443, pre-HTTP failure, alert 90, notebook and summer |
| 0.7.3 managed checks | PASS | Four profiles, 13 origin cases, five maps, callback and invalidation cases, simulated Photon argument and logout |
| Build workflow | PASS | Linux PowerShell 7.4.13, SDK 6.0.428, BepInEx core, temporary simulated game/proxy set and path with spaces. Zero plugin build errors or warnings. Missing CLI, wrong game folder, absent proxy, absent dependency and locked output reported. |
| Live managed HTTP and HTTPS | PASS | Actual 0.10.9 loopback HTTP 8080 and TLS 8443 via temporary proxy, 33 and 36 services, including Gamesight, 455 GameConfigs and Amplitude |
| TLS policy on Linux .NET | PASS | Ephemeral private CA with reachable test CRL. Trusted certificate accepted. Rejected unknown root, wrong hostname, expired leaf, revoked leaf and missing revocation information. No system trust changes. |
| Backend and Luxon 1.5 | PASS | Server suites and encrypted protocol harness, test accounts, login, room admission, logout, ban and rejoin. 36 Authenticate and 1 AuthenticateOnce replies accepted. Synthetic peers made 15 bidirectional exchanges and 10 actors received 900 deliveries. No game or plugin in this wire test. |
| Genuine 0.7.3 build and loading | BLOCKED | No Windows client or genuine generated proxies. No production DLL supplied. |
| Native HTTPS, URI construction, GameConfigs and Amplitude | BLOCKED | Actual game certificate decision and boot flow require Windows run |
| Native account and profile, Photon ticket, NameServer, Master, Game, room entry and synchronization | BLOCKED | Requires native startup and authorized clients |
| User's Caddy CA, Windows policy and stores, Schannel retest, public CA, Tunnel and WSS | NOT TESTED | No access to those deployments |
| Native CPU and memory | NOT TESTED | Managed microbenchmarks exclude engine, network and game |

## Performance

A Linux Release harness with debug off replayed a 36-entry HTTPS discovery callback, 1,000 warmups followed by five sets of 5,000. Managed allocations per iteration were 30,192 bytes on 0.7.2 and 30,528 bytes on 0.7.3. Median process CPU times in the paired run were 72 and 98 microseconds respectively. The 0.7.3 repeat ranged from 66 to 124 microseconds, so timing differences are noisy. Allocation counts include the simulated request and do not measure retained memory. No extra TLS preflight, polling task or trace runs inside the game. The existing dispatch still processes game requests.

## Reproduction

In the extracted patch run the following with SDK 6.0.428. The optional Linux matrix uses Python cryptography and a separate checksum-verified 0.10.9 package. Reserve local ports 8080 and 8443. Its trust file is scoped to the child process. The five expected authentication failures are asserted. DNS is overridden to loopback with the original host and SNI.

```sh
dotnet run --project tests/Checks.csproj
dotnet run -c Release --project tests/Checks.csproj -- --bench
python3 tests/https_matrix.py /path/to/KromaRec-0.10.9-Linux-x86_64 .
```

In the backend package run tools/discovery_test.py and tools/startup_test.py with bin/kromarec as the argument. Additional testing used tools/encrypted_luxon_probe.py from the earlier 0.6.0 package against the extracted backend. See NATIVE-TESTING.md for manual acceptance.
