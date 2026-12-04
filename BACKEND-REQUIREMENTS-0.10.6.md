# Backend requirements for 0.10.6

The observed failures do not establish a required backend code change. The tested 0.10.5 routes supplied the directory, account profile, refreshed credentials and a realtime ticket that Luxon could validate. Keep the following contracts in regression coverage.

| Boundary | Required behavior |
| --- | --- |
| Discovery | Distinct HTTPS service origins, including Auth, Accounts and Matchmaking. Preserve explicit non-default ports. |
| Account | POST /connect/token supports the configured local login and refresh grants. GET /account/me returns the authenticated player ID. |
| Ticket | Authenticated GET /player/connection-info returns success/value with photonAuthToken, photonRealtimeAppId and photonRegion. Return a fresh, bounded-lifetime ticket with the authenticated subject and realtime audience. |
| Luxon | Validate signature, audience, use, expiry, player state and room admission on the server. Retain revocation, ban eviction and per-server handoff checks. |

The certificate chain and DNS are deployment concerns. A refused native trust chain or missing Steam entitlement cannot be fixed by changing an OAuth or Photon response. Record the first differing native request and sanitized status before proposing additional backend routes.

On the reviewed integration path POST /account/me/changepassword succeeded and the previous access token received HTTP 401 on connection-info. The tested flows identified no required change for 0.10.6.
