# Source comparison

Foundation is the verified 0.7.0 package derived from [RecFlare Patch 68f42eb](https://github.com/recflare/patch/tree/68f42eb6614e4fa788603bc0dd8124527c382e30). MODIFICATIONS-0.7.0.md records the historical fork. The MIT files for djdevin, Lapis and the additional KromaRec code are included.

| Area | Source and decision |
| --- | --- |
| Plugin, configuration and game version | Retain the 0.7.0 BepInEx entry point, original sections, Harmony assembly registration, settings postfix and optional Unity telemetry handling. Validate duplicates before binding. |
| HTTP | Keep RecFlare's HTTPManager.SendRequest(HTTPRequest) path. Construct a single absolute IL2CPP URI from validated authority and original escaped path/query. Only the official discovery GET is retargeted. The telemetry filter uses SendRequestImpl only. |
| Callback | Adapt the 0.6.0 bounded byte check, one-shot completion, epoch and account invalidation. Pass valid original responses to the original callback. Reject malformed or stale discovery via a null callback response. Do not synthesize startup responses or mutate the game's own directory. |
| Service contract | Replace the 0.6.0 fixed local host table and unrestricted public extras with validated 0.10.9 profiles. Accept 33 or 36 keys, case-sensitive unique names, a shared scheme, DNS suffix and public port. Allow custom single-label aliases and Moderation sharing API. |
| Photon | Reuse the 0.6.0 signature resolver, SDK query encoder checks, short-lived ticket cache and two NameServer prefixes. Add callback rollback for the owning ticket. Require matching app and encrypted NameServer connection. Master and Game follow the SDK. Server verifies signatures. |
| Exclusions | No older launcher, installer, fixed hosts-file requirements, general request constructor hooks, global TLS changes, device overrides, platform bypasses or duplicate routing hooks. |

The [RecFlare directory](https://github.com/recflare/server/blob/86bdd02063629677f120916d5d419440e0aeee71/apps/ns/src/endpoints.ts) is represented by the backend package's pinned reference fixture. The backend suite compares its decoded object with the 36-name HTTPS response. Live captures under tests/maps cover 0.10.9 variants. Ports in local fixture filenames refer to the unused external HTTPS setting. The actual HTTP ports are in the JSON values.

## 0.7.2 delta from 0.7.1

The original RecFlare patch swaps the discovery host in an IL2CPP UriBuilder. Its server advertises HTTPS origins. The hybrid fork keeps the explicit configured authority and existing BestHTTP dispatch. The KromaRec 0.10.9 DISCOVERY-PROTOCOL.md and RECNET-COMPATIBILITY.md contracts remain the basis for validation. Neither the backend nor its 33/36 service formats changed.

0.7.2 attempted to observe two constructors and a factory. Native reports supersede the earlier managed test assumptions about exception safety.

## 0.7.3

The exact [cdfdf36 baseline](https://github.com/KromaRec/KromaRec-Patch/commit/cdfdf36985cc6383715db9b157fa03a7533a9b78) was checked against its GitHub SHA256SUMS. The three observers were removed, including their installation code. Static declaration inventory remains available. No game TLS callback is installed. The original RecFlare [TLS patch](https://github.com/recflare/patch/blob/68f42eb6614e4fa788603bc0dd8124527c382e30/Patches/DisableTLSPinning.cs) prevents execution of the certificate handler. It is intentionally excluded. The standalone preflight runs outside the game.

Existing valid discovery routing and callback order, Photon bindings, cache and SDK query encoder remain. Admission now closes before conversion and checks completion identity before accepting discovery or a Match credential. Account and Luxon source files remain unchanged. The installer targets 0.6.0 and is optional. No changes were made to KromaRec 0.10.9 or the installer.

## 0.7.4

The 0.7.3 package manifest matched the KromaRec-Patch repository manifest. Direct comparisons of Plugin.cs, SendRequestPatch.cs, ServiceDirectory.cs, PhotonTicketCache.cs, build.ps1 and the project file also matched HEAD at inspection. The current upstream RecFlare certificate prefix still prevents execution of the handler. We keep the original BestHTTP path without that prefix. No new TLS transport, credential provider or global verifier is introduced. Ownership checks apply only to patch state. The 0.10.9 DISCOVERY-PROTOCOL and RECNET-COMPATIBILITY contracts and existing sibling installer layout are unchanged.
