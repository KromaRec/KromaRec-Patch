# Verification · 0.7.4 source candidate

## Genuine user evidence

| Scope | Status | Result |
| --- | --- | --- |
| 0.7.3 Windows managed preflight | PASS | Easy-RSA, online revocation, 36 entries, Gamesight, 455 GameConfigs and Amplitude |
| 0.7.3 BepInEx initialization | PASS | Loader and hooks-disabled messages |
| 0.7.3 native HTTPS discovery and startup | FAIL | Alert 90 in certificate handling, no successful HTTP discovery, URI errors, notebook and summer |
| Confirmation of a native crash | BLOCKED | Exit transitions and upload markers only |

## Local 0.7.4 verification

Linux x64 with .NET SDK 6.0.428, PowerShell 7.4.13 and the verified KromaRec 0.10.9 Linux release. Temporary credentials and keys only.

| Scope | Status | Evidence and limits |
| --- | --- | --- |
| Managed checks | PASS | Four configs, 13 origin cases and five captured service maps. Both directory sizes, 443, 8443, HTTP, aliases and invalid inputs |
| Callback simulation | PASS | Once-only delivery, null/status zero, HTTP errors, redirects, callback throw, reentrant ticket rollback, stale admission and reconnect. New overlap assertion fails against the old prefix and passes with 0.7.4 |
| Managed private trust | PASS | Generated RSA 3072 SHA-256 root and leaf with both SANs, key usage and server EKU. Correct approved root and online CRL. Isolated trust, no Windows or game verifier |
| Negative TLS | PASS | Unknown CA even with matching digest, different approved root, hostname mismatch, expired, revoked, missing CDP and unreachable CRL rejected before HTTP. Malformed DER leaf during TLS 1.2 received fatal alert 42 |
| Caddy and backend | PASS | Caddy 2.10.2 validated and ran an adapted loopback example with explicit leaf, key and HTTP CRL. Managed default and TLS 1.2 on 8443 passed 36 services and all three startup routes. No LAN DNS, actual Easy-RSA keys or game tested |
| Public trust chain | PASS | OpenSSL verified the published Let's Encrypt R12 intermediate to system ISRG Root X1. Partial chain test only |
| Public HTTPS endpoint with online revocation | BLOCKED | Direct DNS unavailable. The outbound proxy substituted its own issuer. No public KromaRec endpoint tested |
| Backend regression | PASS | Release discovery, startup and admin suites. Accounts and profile retrieval, realtime ticket, encrypted Luxon 1.5 NameServer, Master, Game, two-way events, rejoin and room tests via synthetic peers. No game clients |
| Script and simulated build | PASS | Path with spaces, -InspectRecNet, x64 Release compile with substitute game proxies, zero warnings/errors. Separate artificial verifier inventory and trace-label checks. No simulated DLL shipped |
| Genuine Interop build and Windows game load | BLOCKED | No genuine generated assemblies or authorized game environment here |
| 0.7.4 native handshake, discovery, URI acceptance, startup and shutdown | BLOCKED | Require Windows verification. No fix claimed for alert 90, notebook or summer |
| Native account, profile, Photon, room, two-player interaction, WSS and resource use | NOT TESTED | Downstream game tests pending |
| Live public deployment and Tunnel | NOT TESTED | Optional deployment profiles only |

## Reproduction

From the source root, follow README.md for Windows. For an isolated Linux test with an extracted executable backend release and Python cryptography installed, set BACKEND to its absolute root. Use free loopback ports 8080 and 8443. The last test uses an optional trusted Caddy binary. Omit the environment assignment to test the Python proxy alone.

```sh
dotnet run --project tests/Checks.csproj
dotnet run -c Release --project tests/Checks.csproj -- --bench
(cd "$BACKEND" && python3 tools/discovery_test.py bin/kromarec && python3 tools/startup_test.py bin/kromarec && python3 tools/admin_test.py bin/kromarec)
CADDY_BIN="$(command -v caddy)" python3 tests/https_matrix.py "$BACKEND" .
```

The additional encrypted wire run used tools/encrypted_luxon_probe.py from the previous 0.6.0 test package against the release room suite. This external fixture is not a plugin dependency.

With debug off, five runs of 5,000 managed discovery callbacks each after 1,000 warmups measured 30,528 allocated bytes per iteration in both versions. Median process CPU was 86 µs in 0.7.3 and 82 µs in 0.7.4. Ranges overlapped (70–120 and 62–104 µs). The benchmark includes simulated request creation and parsing. It establishes no native performance improvement.
