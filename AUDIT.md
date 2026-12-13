# Focused diff review · 0.5.9

Compared the three source snapshots and their handoffs, the supplied 0.5.8 startup trace, RecFlare HTTP and directory source and the actual 0.10.8 server. The confirmed callback defect was replacing even real 401, 403 and 503 discovery responses with null. Errors now preserve response identity and status without accepting a directory. Stale, malformed successful maps and redirects remain quarantined. This defect did not cause the recorded successful discovery.

Discovery now validates bounded UTF-8 bytes directly, accepts a UTF-8 BOM, leaves the game's text accessor untouched and invokes the original callback once on its original thread outside the session lock. The old three-URI probe constructed different objects and added no useful evidence. Removed it. Retained the existing relative fallback for requests that actually reach it. No new Harmony hooks, dependencies, background work or telemetry. The app can decline Unity analytics preferences. The patch does not collect telemetry.

Reviewed updated production and test inputs, version checks, config profiles, archive inventory and certificate rejection tests. The loader fixture compiles the response array conversion against the pinned Il2CppInterop runtime. Genuine game types remain unavailable. This is a candidate for native testing, not an established fix for notebook.
