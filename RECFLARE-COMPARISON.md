# Source comparison

| Source | Revision | Integration |
| --- | --- | --- |
| recflare/patch | 68f42eb6614e4fa788603bc0dd8124527c382e30 | Plugin entry, discovery request interception, 20230414 AppSettings postfix and Unity opt-out |
| KromaRec/KromaRec | 29482bf0b81eed9a6ce85e48ab7110e2672adaf7 | 0.10.5 contracts and Linux backend binaries used for integration |
| KromaRec/KromaRec-Patch | 18d4d9e83246e6e6c7a2bad2792ff9ecb5e36aff | HTTPS origin validation, service directory, task-specific ticket parsing, method signatures, platform diagnostics and protocol tests |
| KromaRec/KromaRecClient | 58a4c5efdc056f3abea82b146ce0913c14335af4 | Installer staging, game checks, ownership handling and deployment |

The reference patches the public BestHTTP send overload. This adaptation hooks SendRequestImpl, the shared entry used by the KromaRec integration. Discovery preserves the configured port, path and query. The reference sets Photon AppSettings but has no KromaRec connection-info adapter. This version connects the HTTPS callback to both obfuscated SDK authentication methods.

The original license and supplemental notices accompany the source. Device identity manipulation, signature overrides, changes to certificate validation and anti-cheat changes were excluded. Telemetry support uses the public Unity controls. Third-party telemetry suppression and full native equivalence are outside the verified coverage.

### Review findings

At the pinned revision RecFlare's SendRequestPatch intercepts the public send overload. Its AmplitudePatch also identifies the shared SendRequestImpl hook. The reviewed implementation uses that shared hook to observe the directory and connection-info responses once. The Photon postfix retains the upstream settings factory signature and changes Realtime and transport settings. Voice and Chat retain their game defaults. The plugin attempts Unity’s opt-out once at load. Upstream retries on scene changes. The reviewed patch adds no scene subscription, polling thread or separate HTTP client.
