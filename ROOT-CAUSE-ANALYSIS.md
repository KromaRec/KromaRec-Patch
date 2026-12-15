# RecNet startup failure boundaries

## HTTP · 0.7.0 native log around 13:15:39

The plugin loaded and logged a rewrite to ns.rec.test. That message covered neither the response nor the callback. A NullReferenceException with no useful source frame precedes three construction failures. POST api/gamesight/event, GET api/gameconfigs/v1/all and GET api/config/v1/amplitude all report Invalid URI scheme for the same API service. Failed to construct Web request and notebook follow. There is no HTTP status for these calls. Resolving a relative API path requires an initialized service map and an accepted scheme. The error happens at that boundary, before the resulting request can reach the SendRequest hook. Changing the Gamesight response cannot repair that constructor.

The earlier 0.6.0 log shows successful managed validation of API http on 8080 followed by the same symptoms. That is evidence against relying on a second managed map alone. The older stack references CDMLNBEJKKH and FACHPIFDBPF constructors, NOEJICCJIPP.KJMINOEBABI and NDFLHBFOIGB.CEKNNIFPOPG. No captured argument shows whether RecNet rejected HTTP, received an empty scheme, or failed to populate its own service dictionary. The first null could also be unrelated. No specific missing key is established. The exact native cause remains unresolved.

0.7.1 checks bounded original bytes and the three absolute IL2CPP URI round trips before forwarding a valid response once. A callback exception invalidates that attempt's admission state. This code cannot publish the game's private dictionary or establish whether a later asynchronous continuation completed. A missing original callback is logged when debug is on. The code does not patch a guessed overload. An invalid discovery is forwarded as a null response, which requires native error-path testing.

## HTTPS · 0.7.0 native log around 13:18:11

The name server lookup reports SocketException Connection refused, then summer. TCP did not connect for that attempt. There is no evidence of an HTTP redirect or even a completed handshake in this log. A later Steam platform failure is independent. The separately reported unexpected_message(10) is a TLS protocol alert. It can reflect a peer or protocol mismatch. It does not by itself identify a certificate problem or establish that 8080 was selected. A separate earlier user_canceled(90) in certificate processing is also distinct.

The 0.7.0 source set Scheme, Host and Port explicitly. No hardcoded switch from 443 to 8080 was found. 0.7.1 builds the authority once, checks IL2CPP readback, disables discovery redirects and logs the effective port. In fixtures, an incoming port of 9999 was replaced by the configured public port, including implicit 443 and explicit 8443. A TLS proxy accepted the managed client on independent high ports while KromaRec listened on plain loopback HTTP. This does not measure the user's listener or DNS.

## Backend assessment and next native test

GitHub Cargo.toml returned 0.10.8 during review. All protocol tests used the checksum-verified 0.10.9 package. Its minimal directory omits BugReporting, DataCollection and GameLogs. The recflare profile matches all 36 reference keys and default HTTPS values. Both produced valid API origins and live managed responses for all three routes. No malformed service origin was reproduced. The additional keys are an A/B test, not a confirmed requirement.

1. With the HTTPS profile, verify a trusted TLS listener on the configured public port using the live check in README. If it refuses the connection, correct DNS, listener binding, port and network reachability before changing RecNet. If trust fails, repair certificate name, chain and trust. Native pinning can still reject the server.
2. Run with debug and record the discovery scheme and port, accepted API, callback presence and return, three BestHTTP dispatches and backend request outcomes. Compare the backend minimal and recflare profiles without changing other settings.
3. Repeat with isolated HTTP. If URI round trips pass but no API dispatch occurs, collect the first exception stack and the -InspectRecNet signature output. Exact overload, service label, scheme and null state at the constructor are still needed. Do not collect credentials or full URLs. Distinguish a missing callback from a callback that returned but scheduled a failing continuation.
4. Only after startup succeeds, test normal platform login, Match, encrypted authentication and two actual players. No change to anti-cheat, signatures, pinning or platform authorization is part of this test.
