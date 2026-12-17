# Failure boundaries for 20230414

## HTTP test with 0.7.2

The developer confirmed loading, HTTP discovery and acceptance of 36 services. The observed factory URI was absolute, canonical, matched the directory and agreed with managed parsing, using HTTP port 8080. RecNet still rejected construction for Gamesight, GameConfigs, Amplitude and DataCollection. A prior HTTPS factory input passed before the plugin redirected discovery. This weakens the malformed-URI hypothesis for those observed calls. It does not show that the same API operation would pass under HTTPS. Scheme policy is the leading hypothesis. Keep the four endpoints and directory profile fixed for a comparison.

## HTTPS test with 0.7.2

Discovery targeted ns.rec.test port 443. The callback reported status zero and the Unity log placed user_canceled(90) in LegacyTlsAuthentication.NotifyServerCertificate inside the BestHTTP BouncyCastle handshake. No HTTPS service map was received in that attempt. The most useful boundary is the peer certificate handler. The log lacks a certificate-specific rejection reason, verified chain, application verifier identity or evidence of pinning. Schannel's separate revocation error and successful browser access cannot identify this verifier.

Subsequent native boot operations reported Invalid URI scheme, notebook and summer. The patch can reject a map and clear its own state. The original completion delegate and asynchronous game boot flow still run. A pending request, fallback path or partially initialized game directory could explain the later construction attempts. There is no captured post-failure argument or proof of which internal branch ran. Replacing the callback with a synthetic success or dropping it would conceal the failure. No game response or successful service map is manufactured.

## Exception boundary

The two constructor targets produced backend initialization warnings. The prior installation counter established attempts only. With the factory detoured, an exception crossing the bridge was followed by additional null references. A trampoline failing to propagate an exception or returning a null object could explain this, but neither a native return value nor the matching uninstrumented stack is available. The managed test could only exercise ordinary CLR returns. To eliminate this variable 0.7.3 installs zero constructor or factory observers, even with an older configuration. No claim is made that an unrelated game null reference cannot occur.

## Changes supported by code and tests

- 0.7.2 could mark a non-null status-zero response invalid and replace it with null, while logging a status that appeared to be HTTP. Preserve actual transport failure objects and null completions once. Distinguish failures before HTTP from HTTP error statuses. Existing 4xx/5xx handling remains.
- Invalidate admission before converting a discovery URI. Reject invalid, stale or incomplete 200 responses. Check the completion origin and escaped path/query against the original request before accepting a service map or capturing a Match ticket. A missing original discovery callback cannot initialize plugin admission.
- Keep the 33/36 contract. A failed attempt clears the previous map and ticket. An older response cannot publish over a newer generation. Reentrant callback failure rolls back only its own admission. The server remains the issuer and verifies tickets.
- The standalone preflight checks system trust and reports certificate evidence. No supported game-specific private CA registration method was established. Compare the public-certificate deployment with the same backend over a private network before considering additional client changes.

The certificate rejection cause, native HTTPS API construction and both game error codes remain open.
