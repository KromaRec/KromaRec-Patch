# KromaRec 0.10.6 and future contracts

The tested backend archive has SHA-256 c5980717f83e77e0137a7e111747ba8109b34f67987cc7391f0d7636d2408baa. The executable reported 0.10.6. The tests used disposable databases, fresh secrets and loopback endpoints. The remote Cargo.toml returned 0.10.5 during review.

| Boundary | Confirmed behavior to preserve |
| --- | --- |
| Discovery and startup | Distinct bare HTTPS service authorities, including Auth, Accounts, API and Matchmaking. The game version check accepts 20230414. Preserve Host, ports, SNI, full certificate chains and WebSocket upgrades. |
| Authentication | POST /connect/token handles configured create_account, password and refresh_token grants. GET /account/me identifies the current account. Password rotation invalidates the previous bearer. Launcher uses an access credential for its own profile. Game renewal remains a separate flow. |
| Realtime | GET /player/connection-info on Matchmaking requires valid account authorization. Preserve the success/value shape, photonAuthToken, photonRealtimeAppId, photonRegion and account subject. Keep signature, expiry, generation, capacity, privacy and admission checks server-side. |
| Social and rooms | Backend tests exercised relationships, friend requests, invitation pushes, party recipients, privacy, room allocation, leave/rejoin and SignalR presence. The game must issue the supported requests. |
| Matchmaking | 0.10.6 tested the QoS endpoint, v2 room and subroom requests, private player denial and shared allocation. Earlier missing-route observations for these cases are superseded. Presence logout has application-specific semantics. Do not equate a successful logout HTTP status to global bearer revocation. |
| Luxon 1.5 | The server-issued handoff, encrypted authentication, rejection of unauthorized or expired admissions and eviction after password, logout and ban transitions passed at the protocol boundary. |

## Remaining gaps

The supplied compat/routes-0.10.6.md marks 518 registrations missing, including POST /matchmake/invite/:inviteId, party chat threads and edits to account display name and username. It marks /invite and v2 matchmaking partial. A delivered invitation notification does not prove a join-by-invite-ID route. No new mandatory server change emerged on the specific passing flows. Prioritize an unimplemented call after recording its actual method, host, sanitized path, status and impact on 20230414. Keep negative admission cases in regression coverage. No additional login exchange, platform replacement or server contract was introduced.
