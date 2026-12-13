# KromaRec 0.10.8 and Luxon 1.5

Use the unmodified backend release. Start from its documented environment files, private keys, disposable database and assets. Use its check-config before starting. Never expose the admission gate. Set KROMAREC_PHOTON_REGION=eu and KROMAREC_PHOTON_REALTIME_APP_ID=7a6eafd9-8a49-47bd-98da-c743525a3e72. Match the Luxon configuration. Keep secrets server-side.

| Variable | Isolated LAN | Public HTTPS example |
|---|---|---|
| KROMAREC_NETWORK_MODE | local-http | https-proxy |
| KROMAREC_DOMAIN | rec.test | operator's DNS suffix |
| KROMAREC_BIND | 192.168.1.219:8080 | 127.0.0.1:8080 |
| KROMAREC_HTTP_CLIENT | 192.168.1.206 | unset |
| KROMAREC_HTTPS_PORT | unset | 443 |

The LAN profile permits one remote client. For two independent PCs use trusted HTTPS. Never broaden the plaintext listener. For the HTTPS profile, preserve the original Host and WebSocket upgrade. Reject public plaintext. Ensure a trusted local proxy supplies a single X-Forwarded-Proto value of https for genuine TLS requests, replacing untrusted headers. Disable caching of API/auth responses. Keep TLS chain, hostname and revocation enforcement. Cloudflare Tunnel is optional for HTTP services and WSS. Supply a separate authorized UDP path for NameServer, Master and Game.

GET / at discovery must return a JSON object of 33 distinct service names and absolute origin strings. The isolated examples in config/local-services.json and config/local-tls-services.json show exact names. Matchmaking uses match, Images uses img, Notifications uses notify and StringsCDN uses strings-cdn. Non-default external ports must appear in all advertised origins. Startup requires Gamesight POST 200 with an empty body, GameConfigs GET 200 with a nonempty JSON list and Amplitude GET 200 with a JSON object. The test tools send an empty Gamesight request without event data.

config/https-8080.cfg and the matching environment and Caddy examples are optional lab controls. They require trusted TLS on 8080. The earlier private-CA native run failed. The legacy split lab profile pins HTTPS services on 443 with HTTP discovery. It retains the trust limitations of plaintext discovery. Never use either lab setup as evidence of public readiness. No backend or Luxon change is established by the available traces.
