# Native startup investigation · 0.7.6

## Confirmed on 0.7.5

The supplied Windows loader trace confirms successful 0.7.5 initialization and an HTTPS GET to ns.rec.test on 443. Dispatch and callback both report managed thread 1. Alternate SSL is on at both observations. The request and manager report the same interface name. The completion exception is a native TlsFatalAlert. LegacyTlsAuthentication.NotifyServerCertificate is the first relevant frame. No HTTP status or directory was received. The original callback returned with present=True, forwarded=False, accepted=False. No service directory was published by the patch.

The three Invalid URI scheme failures and notebook follow this exchange. Summer explicitly reports alert 90. A missing native service table is plausible. There is no successful native HTTPS comparison that isolates a constructor defect. Earlier HTTP-only failure remains a separate observation. PreparingToExit precedes Photon Voice and PUN disconnect exceptions, then ReadyForExit appears. There is no basis here to suppress termination or patch the constructors.

## What the evidence does not establish

The genuine RecNet.Runtime report names the interface and getter signatures, not the concrete verifier, its rejection condition or trust source. 0.7.5 looked for GetIl2CppType on an interface proxy with no such base method. Equal wrapper names do not prove instance equality. Windows managed TLS 1.2, online CRL, 36 entries and 455 configurations passed in the supplied test. They do not prove native acceptance. Alert 90 alone cannot distinguish pinning, a separate trust list, hostname policy or a chain-building failure.

## Functional correction and limits

A positive HTTP status could previously pass the original URI comparison despite a different effective CurrentUri or a residual transport exception. 0.7.6 checks both addresses and the absence of an exception before accepting a 200 for Discovery or capturing a Match ticket. A changed origin, port, path, query or fragment cannot satisfy the gate. The original ticket callback remains under game control. The new checks operate after transport and therefore cannot fix a pre-HTTP TLS rejection. No evidence places these cases in the observed incident.

## Patch lifecycle

1. The existing SendRequest prefix redirects the discovery GET to the configured authority. A new root discovery clears patch admission and ticket state before URI conversion. BestHTTP owns transport, TLS and scheduling. There is no redirected retry or TLS fallback.
2. Completion runs inline on the invoking thread once. Null, status zero and HTTP errors reach the original callback as failures. In 0.7.3 forwarded=True could therefore mean a failure. The new debug line distinguishes a non-null forwarded response from an accepted directory. Thread IDs are managed observations only.
3. Only a matching HTTP 200 with a callback can publish. The byte limit is 128 KiB. Check the entire 33/36-key object, authority, scheme, port, duplicate names and three startup URI round trips before publishing under the generation lock. Reject malformed, moved and superseded successes by passing null. No synthetic HTTP success is generated.
4. Publication is local to the patch and precedes the original callback for reentrant calls. A thrown callback rolls back the owning generation and tickets and propagates the exception. A normal return does not prove that RecNet committed its own table. No native state is mutated to stop queued continuations.
5. The previous installation failure path could erase a newer successful discovery. The 0.7.4 regression reproduces this with a nested completion during delegate conversion. Rollback now checks ownership. This correction is independent of the TLS alert. No evidence places this race in the supplied run.

A failed discovery blocks new patch ticket capture and invalidates cached credentials. The patch does not control server-side issuance or cancel the game's own work. Debug logging omits bodies, query strings, tokens and certificate contents.

