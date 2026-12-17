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

The new optional observer resolves only the three supplied signatures from RecNet.Runtime and leaves the original arguments, return values and exceptions alone. Registration uses a separate Harmony owner. No constructor rewriting or additional HTTP dispatch hook was added. The upstream TLS, device, platform and signature overrides remain excluded. Account and Luxon source files are unchanged.
