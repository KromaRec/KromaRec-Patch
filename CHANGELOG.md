# 0.4.0 changes

* The HTTPS service directory can supply the match origin. Existing deployments can keep an explicit MatchUrl including its port. Automatic mode recognizes match traffic only after a valid directory has been received.
* Discovery reuses the parsed request URI. Optional Harmony TLS observers now live in DiscoveryTlsDiagnostics.cs. The game retains its verifier and the server retains admission authority.
* The installer accepts the optional origin and verifies the 0.4.0.0 plugin assembly. HTTPS preflight tests exercise both configuration modes.

# 0.3.2 client integration

- Target backend 0.10.5 in the integration suites, reuse validated discovery origins and add a read-only Windows Schannel diagnostic.
- Evict expired credentials on lookup, redact credential formatting and test session renewal followed by fresh connection-info. Add an offline typed Photon SDK check. Verify the staged installer DLL matches the original source hash.

- Validate the complete 0.10.4 service directory and cover missing services in the managed regression.
- Add a Windows-compatible HTTPS preflight with an optional explicit CA, bounded JSON reads, duplicate checks, redirect rejection and per-stage errors. Add a TLS regression using an isolated backend.
- Check the backend executable version before the disposable account integration test.
- Require plugin assembly 0.3.2.0 when staging the installer. Verify the staged assembly identity and compute the payload checksum from the staged DLL.
- Keep native certificate verification, platform initialization and Photon admission guards in place.

# Changelog

## 0.3.0 development preview

- Resolve both reported 20230414 Photon auth signatures by exact types and parameter lists. Require both before enabling the RecNet integration.
- Gate KromaRec Photon authentication and defer the settings factory override until the native auth value roles are verified.
- Add a standalone BepInEx probe, offline interop reports, and regression coverage for method discovery, diagnostic labels, config, ticket lifetime and reconnect callbacks.
- Remove the inherited EAC readiness and challenge hooks and the CheatManager and DUID overrides.
- Keep RecNet HTTPS discovery, fixed-route diagnostics, and native Unity scene diagnostics available for startup testing. Photon response and stage diagnostics on this branch await the Windows-specific bindings.
