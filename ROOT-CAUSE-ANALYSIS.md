# RecNet startup · evidence as of 2026-12-13

## Confirmed failure boundaries

**HTTP, 0.5.9.** The developer reports loader, hooks, GET / and acceptance of the HTTP directory on 8080. The earliest reported RecNet exception is a null reference in the path containing NOEJICCJIPP.KJMINOEBABI and NDFLHBFOIGB.CEKNNIFPOPG. Earlier stacks show CDMLNBEJKKH..ctor, FACHPIFDBPF..ctor, CDMLNBEJKKH.GPGHDDABLEF and NDFLHBFOIGB+CNKMFIAEBDB.MoveNext during the scheme failure. These are frame names, without resolved overloads or argument values. No matching game-originated startup HTTP completions were demonstrated. A later missing-key error supplies neither a key nor a dictionary identity. The precise root cause is open.

**HTTPS, 0.5.9.** The supplied Windows log reaches the configured ns.rec.test:8080 GET, then reports failure before HTTP with user_canceled(90) in LegacyTlsAuthentication.NotifyServerCertificate. Certificate processing blocked that run. The separate Schannel runs reported CRYPT_E_NO_REVOCATION_CHECK under both TLS versions despite browser, OpenSSL and root-store checks. BestHTTP's underlying rejection reason remains unknown. The later Steam error is a separate observation.

## Confirmed integration defects and changes

| Evidence | Decision in 0.6.0 | Scope |
|---|---|---|
| Both 0.5.9 dispatch prefixes could process the same request. The completion observer on SendRequestImpl emitted the discovery marker. | One dispatch prefix handles routing and observation. No global interception of constructors. | Removes duplicate routing. Confirm the later rewrite still takes effect before connection selection on Windows. |
| A relative path alone has no authority. The old three-route resolver runs only after a request exists. | Removed destination guessing and startup-specific HTTP logging. | Prevents unrelated relative calls being assigned the API authority. Cannot repair an earlier constructor failure. |
| In 0.5.9 an exception escaping the original callback could leave the accepted epoch and a reentrant ticket active. | Roll back admission and that ticket only for the current epoch, then propagate. Exercise both rollback and supersession in tests. | A managed lifecycle defect. No evidence that this caused the observed native null. |
| An observer installation failure could leave HTTPS discovery without validation. | Fail discovery observer setup explicitly, with admission already closed. | Harmony propagation across IL2CPP remains unverified. |
| A user configuration had two MatchUrl definitions. The original profiles in the inspected archive included https-8080.cfg. | Reject duplicates before binding, enforce every expected path in build and extracted-tree tests. | Configuration ambiguity is reproducible. The source of any earlier missing file is unknown. |
| Prior synthetic URI and reflected log probes gave no constructor argument values. | Removed the Unity frame listener and probe plumbing. Validate bounded UTF-8 once. | Keeps the original valid game response and avoids extra callback work. |

## Hypotheses requiring a controlled run

1. **Scheme policy.** RecFlare emits HTTPS. HTTP discovery succeeding says little about a separate native request type. Test with trusted HTTPS end to end. A successful public run changes host and possibly port too. Attribute the result specifically to scheme only with equivalent origins and an identified native check.
2. **Service contract.** The 33 expected keys match the backend. RecFlare lists three additional labels. Resolve the specific failing lookup or null field before adding any service. No invented endpoints are supplied.
3. **Initialization order.** Correlate the first null with the actual game callback and dictionary population. An earlier exception could interrupt initialization. Its order alone cannot establish causation.
4. **Arguments.** The old IL2CPP probe combined a known origin and literal paths. The actual constructors may receive a different argument, an unset field or a different service identifier. Compare the selected overload and sanitized inputs at the first failure if supported instrumentation is available.

## Rejected explanations and next evidence

The 0.10.8 server answers all three routes under direct and TLS tests. A missing handler would require an HTTP request to arrive first. A late BestHTTP patch cannot change a constructor that already threw. Neither the successful URI probes nor the unsuccessful TLS run establishes whether native HTTP works. No evidence connects platform initialization to the TLS alert.

Obtain the genuine wrapper report and the paired runs in NATIVE-TESTING.md. Check the first exception before changing any binding. No private assembly, API key, account data or raw traffic is needed in a shared report.
