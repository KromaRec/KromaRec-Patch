# Verification · 2026-12-14

PASS indicates the listed scope ran successfully. FAIL records an observed unsuccessful run. BLOCKED means a prerequisite was unavailable. NOT TESTED means no run is claimed.

| Scope | Status | Evidence |
| --- | --- | --- |
| 0.7.0 Windows BepInEx load | PASS | Supplied prior log, version 0.7.0 only |
| 0.7.0 HTTP native startup | FAIL | Three constructor errors followed by notebook |
| 0.7.0 HTTPS native discovery | FAIL | Connection refused followed by summer |
| 0.7.1 managed regression | PASS | Three profiles, origin rejection, 5 backend captures, URI rewrites, callback order and duplicates, rollback, forced conversion and URI failures, session invalidation, encrypted-peer requirement |
| Script and simulated build | PASS | Linux PowerShell 7.4.13, SDK 6.0.428, BepInEx core, HarmonyX and temporary synthetic game/Interop types, path with spaces. Zero warnings or errors in plugin build. Optional signature scan marked absent symbols unresolved. |
| Backend discovery and API | PASS | 0.10.9 discovery_test.py and startup_test.py. Both profiles, aliases, route isolation, 455 GameConfigs, empty Gamesight acknowledgement and Amplitude config |
| Direct managed live preflight | PASS | Two HTTP and two HTTPS loopback runs using actual 0.10.9 and temporary local reverse proxy with per-process test trust. Both untrusted TLS attempts rejected. DNS overridden only in this test. |
| Backend sign-in and session tests | PASS | rooms_smoke.py with secure Luxon, test accounts, logout, ban and fresh admission |
| Photon parameter 216 | PASS | Temporary harness replayed live tickets in reconstructed Match responses through the managed code with synthetic Photon types. SHA-256 of the resulting parameter matched the encrypted probe input on first successful operations 230 and 231. This did not capture game packets. |
| Luxon 1.5 protocol clients | PASS | Separate encrypted probe against real server processes accepted 36 Authenticate and 1 AuthenticateOnce responses. Name, Master, Game, bidirectional events, leave, rejoin, invalid ticket rejection and 900 deliveries with 10 synthetic actors passed. |
| 0.7.1 genuine Interop compile and Windows load | BLOCKED | No genuine 20230414 proxies or Windows runtime available. No production DLL supplied. |
| 0.7.1 native directory, callback and construction | BLOCKED | Requires genuine proxies and game. Native URI round-trip code was exercised with doubles only. |
| 0.7.1 game-originated Gamesight, GameConfigs, Amplitude, login | BLOCKED | Requires native startup |
| Native Photon ticket, room entry and player synchronization | BLOCKED | Requires authorized sessions and actual clients |
| User LAN, DNS, Caddy, Steam, VR, Voice and Chat | NOT TESTED | No access to deployment or hardware |

## Reproduce

Run the README managed suite and profile preflight. In the 0.10.9 package run the following separately on a test host.

```sh
python3 tools/discovery_test.py bin/kromarec
python3 tools/startup_test.py bin/kromarec
python3 tools/rooms_smoke.py bin/kromarec --secure-luxon bin/luxon-kromarec-x86_64-linux-gnu
```

The developer's additional encrypted probe used tools/encrypted_luxon_probe.py from 0.6.0 with a temporary digest comparison. Temporary test certificates, harness files, test credentials, generated binaries and game dependencies are excluded. The managed fixtures shipped under tests do not attest to native compatibility.
