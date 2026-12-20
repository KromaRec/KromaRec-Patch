# Native startup investigation · 0.7.5

## First failure observed in 0.7.3

The Windows preflight passed online revocation and both hostnames, returned 36 origins and loaded 455 configs. The earlier Windows revocation error is no longer reproduced. The supplied Player.log excerpts show alert 90 at lines 700–701 inside LegacyTlsAuthentication.NotifyServerCertificate while processing a BestHTTP BouncyCastle handshake. Discovery reported no HTTP status. No successful directory was observed. This locates the failure stage. The verifier decision, policy, selected roots and precise cause are unknown.

The URI exceptions follow the alert. Calls from MoveNext through GPGHDDABLEF and the two constructors can fail before HTTPManager sees the API requests. A missing native service table could explain this run. In 0.7.2, accepted HTTP discovery and canonical HTTP factory inputs still failed. There may be a separate HTTPS-only constraint. Only a successful native HTTPS discovery followed by actual API receipt distinguishes these cases. No URI substitution or retries have been added.

The header delegate frames around lines 838, 925 and 1009 are adjacent to Unity exception logging and task continuations. They do not prove a header defect or a request on the wire. The exit sequence reaches PreparingToExit before Voice and PUN disconnect exceptions, then ReadyForExit. This shows an application-directed exit path. Its trigger and final process status remain unknown. Uploading Crash Report also occurs before shutdown. A report marker alone cannot establish a native crash. Correlate time, Windows Error Reporting, exception code and a local dump before classifying a crash. Never share raw dumps or account logs.

## Patch lifecycle

1. The existing SendRequest prefix redirects the discovery GET to the configured authority. A new root discovery clears patch admission and ticket state before URI conversion. BestHTTP owns transport, TLS and scheduling. There is no redirected retry or TLS fallback.
2. Completion runs inline on the invoking thread once. Null, status zero and HTTP errors reach the original callback as failures. In 0.7.3 forwarded=True could therefore mean a failure. The new debug line distinguishes a non-null forwarded response from an accepted directory. Thread IDs are managed observations only.
3. Only a matching HTTP 200 with a callback can publish. The byte limit is 128 KiB. Check the entire 33/36-key object, authority, scheme, port, duplicate names and three startup URI round trips before publishing under the generation lock. Reject malformed, moved and superseded successes by passing null. No synthetic HTTP success is generated.
4. Publication is local to the patch and precedes the original callback for reentrant calls. A thrown callback rolls back the owning generation and tickets and propagates the exception. A normal return does not prove that RecNet committed its own table. No native state is mutated to stop queued continuations.
5. The previous installation failure path could erase a newer successful discovery. The 0.7.4 regression reproduces this with a nested completion during delegate conversion. Rollback now checks ownership. This correction is independent of the TLS alert. No evidence places this race in the supplied run.

A failed discovery blocks new patch ticket capture and invalidates cached credentials. The patch does not control server-side issuance or cancel the game's own work. Debug logging omits bodies, query strings, tokens and certificate contents.

## 0.7.5 decision

The only actual native failure available here is from the earlier run. The two local recnet-signatures reports came from synthetic assemblies. GitHub main had a 0.7.3 manifest. The unstable branch is a different native redirector. Neither supplies the requested game's TLS implementation. The baseline is the verified 0.7.4 source tree.

A 36-service body is fully parsed and validated before the unchanged response reaches the original callback. The patch retains only the origins it consumes and a validated count. Native publication remains owned by RecNet. Checking the count or callback return cannot prove that all native service lookups work. Compare the next actual API dispatch with a corresponding server receipt. If TLS fails before HTTP, changing JSON or manufacturing a directory cannot address that failure.

The 0.7.4 race guard and exception rollback are retained. There is no evidence for a new constructor, factory, header or shutdown patch. Debug snapshots are observational. No new transport is enabled.
