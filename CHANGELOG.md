# 0.5.0

- Restored the reference AppSettings factory hook for Realtime UDP, server, port, region and app ID. Voice and Chat keep their game settings.
- Replaced the unconditional 0.4.0 authentication rejection with per-operation custom authentication on the configured encrypted NameServer peer.
- Guarded discovery and ticket callbacks against out-of-order completion. Preserved game callbacks. Restricted redirect handling for discovery and credential endpoints.
- Reduced the plugin to required network hooks and Unity’s supported telemetry controls. Removed body and query logging.
- Updated the installer’s required DLL identity and setup version. Serialized installer staging and compilation across concurrent builds.

## Pre-native review, 2026-12-03

- Prevented connection-info callbacks overlapping logout, token renewal, login or password rotation from restoring stale credentials.
- Required successful directory validation with an explicit MatchUrl and rechecked the ticket after constructing the Photon auth argument.
- Consumed successful ticket responses once and checked raw response size before decoding. Retained only the Auth and Match origins after directory validation.
- Rejected conflicting depot manifest headers. Added installer staging regressions and a compile-only test using the pinned loader APIs.
