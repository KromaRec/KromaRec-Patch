# 0.5.9 · implementation comparison

Checked [SendRequestPatch.cs](https://github.com/recflare/patch/blob/main/Patches/SendRequestPatch.cs), [endpoints.ts](https://github.com/recflare/server/blob/main/apps/ns/src/endpoints.ts) and [ns.app.ts](https://github.com/recflare/server/blob/main/apps/ns/src/ns.app.ts). The patch MIT notice is retained in LICENSE-RecFlare. No new upstream code copied.

| Stage | RecFlare | KromaRec |
|---|---|---|
| Discovery | GET / returns buildEndpoints JSON with HTTPS host strings and optional subdomain overrides. | 0.10.8 src/main.rs builds the same kind of map, with a suffix for nonstandard ports. The 33 matching keys include API. Three reporting labels are omitted. |
| Request | Public BestHTTP SendRequest takes a constructed request. UriBuilder swaps the discovery host. | Public prefix routes discovery to the configured scheme, host and port. Shared SendRequestImpl also observes session and ticket callbacks. Neither runs inside the failing constructor. |
| Callback | Debug wrapping reads response text and forwards the response. | Directory validation is mandatory in the local flow. Successful bytes are validated before the game delegate. Ticket state commits under a lock. Delegates run outside it on the delivering thread. No worker or Unity thread dispatch was added. |
| Initialization | Native construction, service dictionary population and coroutine scheduling are outside those sources. | Same limitation. The patch validates a map and stores API, Auth and Match origins. It does not initialize the private game dictionary. |

The upstream HTTPS representation motivates the controlled trial. Its host replacement alone cannot fix a constructor that has not submitted a request. TLS trust overrides and payload logging are excluded.

# 0.5.7 · Discovery

[RecFlare SendRequest](https://github.com/recflare/patch/blob/68f42eb6614e4fa788603bc0dd8124527c382e30/Patches/SendRequestPatch.cs) receives an existing request. The [server map](https://github.com/recflare/server/blob/d130f08ecd98c2bf0209e296392bc012aa17246d/apps/ns/src/endpoints.ts) generates HTTPS origins and [GET /](https://github.com/recflare/server/blob/d130f08ecd98c2bf0209e296392bc012aa17246d/apps/ns/src/ns.app.ts) returns that map. KromaRec 0.10.8 src/main.rs omits BugReporting, DataCollection and GameLogs. Both include API. KromaRec local-http advertises HTTP with explicit port 8080. The optional split directory uses the 33 real KromaRec HTTPS origins, with no fabricated collectors or transport downgrade.

# 0.5.6 · Routing

RecFlare Patches/SendRequestPatch.cs sets the host through UriBuilder on an existing ns.rec.net request. That preserves the original scheme and port. KromaRec replaces the discovery authority and scheme with the configured origin, then validates the returned map. The local resolver uses the API service's own port. Neither SendRequest hook can repair an exception thrown before the request exists. RecFlare's approach supplies no evidence that the game accepts cleartext service URLs.

# 0.5.4 trust comparison

The upstream README explicitly documents skipping server certificate validation. Its SendRequest patch replaces the ns.rec.net host and its Photon postfix configures the SDK. KromaRec uses the same public request entry, preserves the configured HTTPS port and observes the internal callback once for directory and ticket state. It retains BestHTTP certificate checks and application protections. Upstream success therefore cannot establish trust for KromaRec.

The KromaRec 0.10.6 example Caddyfile uses tls internal for rec.test. The actual deployment chain and the game's trust policy are unknown. A Windows trust success can coexist with a rejection by the game. The generic TLS alert cannot distinguish a private root, a missing intermediate, a hostname mismatch or application-specific trust rules.

References: https://github.com/recflare/patch/blob/main/README.md and https://github.com/recflare/patch/blob/main/Patches/SendRequestPatch.cs

# 0.5.3

Reviewed recflare/patch Patches/SendRequestPatch.cs and PhotonPatches.cs and recflare/server README. Like the public RecFlare hook, DiscoveryPatch now routes the exact official discovery host early. It uses the configured HTTPS authority including the port. The shared implementation remains the single callback observer and handles direct internal requests. KromaRec retains its own session generation and encrypted ticket exchange. No credential bodies are logged. The following comparison describes the earlier baseline.

# Source comparison

| Source | Revision | Integration |
| --- | --- | --- |
| recflare/patch | 68f42eb6614e4fa788603bc0dd8124527c382e30 | Plugin entry, discovery request interception, 20230414 AppSettings postfix and Unity opt-out |
| KromaRec/KromaRec | 29482bf0b81eed9a6ce85e48ab7110e2672adaf7 | Historical 0.10.5 baseline. This revision tests the separately delivered 0.10.6 release. |
| KromaRec/KromaRec-Patch | 18d4d9e83246e6e6c7a2bad2792ff9ecb5e36aff | HTTPS origin validation, service directory, task-specific ticket parsing, method signatures, platform diagnostics and protocol tests |
| KromaRec/KromaRecClient | 58a4c5efdc056f3abea82b146ce0913c14335af4 | Installer staging, game checks, ownership handling and deployment |

The reference patches the public BestHTTP send overload. This adaptation hooks SendRequestImpl, the shared entry used by the KromaRec integration. Discovery preserves the configured port, path and query. The reference sets Photon AppSettings but has no KromaRec connection-info adapter. This version connects the HTTPS callback to both obfuscated SDK authentication methods.

The original license and supplemental notices accompany the source. Device identity manipulation, signature overrides, changes to certificate validation and anti-cheat changes were excluded. Telemetry support uses the public Unity controls. Third-party telemetry suppression and full native equivalence are outside the verified coverage.

### 0.5.2 sources

The authoritative source is the 0.5.1 archive verified in CODE-AUDIT.md. The repository revisions above describe the earlier comparison. The GitHub backend Cargo.toml examined for this update still exposed 0.10.5, and the separate installer repository exposed 0.4.0. The updated bundled project uses the verified local delivery. Original MIT notices and credit remain in the source. The launcher has its own Apache-2.0 license.

### Review findings

At the pinned revision RecFlare's SendRequestPatch intercepts the public send overload. Its AmplitudePatch also identifies the shared SendRequestImpl hook. The reviewed implementation uses that shared hook to observe the directory and connection-info responses once. The Photon postfix retains the upstream settings factory signature and changes Realtime and transport settings. Voice and Chat retain their game defaults. The plugin attempts Unity’s opt-out once at load. Upstream retries on scene changes. The reviewed patch adds no scene subscription, polling thread or separate HTTP client.


The manifest-free revision starts from the delivered 0.5.2 sources. It follows the RecFlare GamePath/local Interop reference pattern and retains KromaRec's additional compatibility checks. It adds no new upstream runtime patches.
