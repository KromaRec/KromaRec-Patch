# TLS compatibility and deployment

## Separate validation paths

The supplied 0.7.2 trace names BestHTTP.SecureProtocol.Org.BouncyCastle.Crypto.Tls and LegacyTlsAuthentication.NotifyServerCertificate. The failure occurs while the peer certificate is being handled. Upstream [BestHTTP documentation](https://besthttp-documentation.readthedocs.io/en/dev/7.GlobalTopics/HTTPS/) describes configurable certificate verification. It cannot identify this game's installed verifier or trust store. RecFlare's DisableTLSPinning.cs skips the callback. That would remove verification and is excluded. Its filename does not establish pinning.

The game may use a bundled root set, an application verifier, platform trust, or additional certificate requirements. Metadata inspection can locate member declarations only. There is no verified API here to add a root to this game's verifier while retaining all existing checks. Native TLS is untouched. The optional standalone client uses system trust, requests [online revocation checks](https://learn.microsoft.com/en-us/dotnet/api/system.net.security.sslclientauthenticationoptions.certificaterevocationcheckmode), checks for SAN and time validity and rejects every OS policy or chain error. Its diagnostic callback is scoped to the test handler. It cannot affect the game or the system.

[Microsoft's HRESULT reference](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-erref/705fb797-2175-4a90-b5a3-3918024b10b8) describes 0x80092012 as inability to check revocation. This alone neither proves revocation nor explains alert 90. A browser can have a different cache, revocation policy or chain. The presence of AIA does not prove that OCSP works. Check system time, certificate period, server-auth usage, SAN, intermediates, correct SNI and reachability of the issuer's revocation services. Serve the leaf and required intermediates. Keep the root in the verified trust store.

## Local HTTPS

Use config/Caddyfile.lan.example and the strict backend settings in config/backend-pairing.md. Caddy uses an internal CA on this profile. Keep the CA data persistent. A regenerated CA changes trust. Obtain the current root's SHA-256 fingerprint independently from the server administrator. On the server, using the actual public root certificate path, run `openssl x509 -in root.crt -noout -fingerprint -sha256`. Never transfer the CA private key. Compare the fingerprint with the authorized CA before any administrator-managed provisioning. This package installs no roots.

On Windows the following read-only check expects 64 hexadecimal digits, without separators. Review the script before running it.

```powershell
$fingerprint = (Read-Host 'Verified root SHA256').Replace(':','').Trim()
.\scripts\Get-TrustedRoot.ps1 -Sha256 $fingerprint
Resolve-DnsName ns.rec.test
Test-NetConnection ns.rec.test -Port 443
curl.exe --noproxy "*" -v https://ns.rec.test/ -o NUL
curl.exe --noproxy "*" -v https://api.rec.test/api/gameconfigs/v1/all -o NUL
dotnet run --project .\tests\Checks.csproj -- .\config\https.cfg
```

The expected LAN destination is 192.168.1.219. Check that the *same* CA issued the served chain, with SANs for ns and all required hosts. A matching root does not supply missing revocation information. If the private issuer cannot provide required status checks, use an issuer that can. Do not ignore failures or downgrade a login to HTTP. Native private-CA support remains unknown.

## Publicly trusted HTTPS with private networking

Choose a real controlled DNS suffix, for example replacing example.org everywhere below. Obtain a publicly trusted certificate for the apex and wildcard using your authorized DNS validation workflow. A wildcard covers one subdomain level. An existing public CA certificate can be served entirely over LAN or VPN through split DNS. This does not require opening public game ports. Use the actual target domain in the certificate and game profile. A certificate for a different domain cannot authenticate rec.test.

1. Copy config/public-https.cfg to a separate file. Replace ns.example.org with the chosen discovery name. The placeholder is rejected. Configure DNS for every service, not only ns. Point local clients at the proxy over LAN or VPN.
2. Use config/Caddyfile.public.example with the matching full chain and protected private key. Arrange renewal and reload. Keep the origin on 127.0.0.1:8080 with https-proxy mode, KROMAREC_DOMAIN set to the selected suffix, KROMAREC_HTTPS_PORT=443 and KROMAREC_DISCOVERY_PROFILE=recflare. Preserve Host, upgrades and one trusted X-Forwarded-Proto https. Do not proxy 8081.
3. Validate the merged Caddy configuration before reloading. Run the preflight with the edited file. Check both discovery and API. Public trust is a compatibility test, not a guarantee of application acceptance. [Caddy HTTPS reference](https://caddyserver.com/docs/automatic-https).

## Optional Cloudflare Tunnel

Use the public hostname profile with a dedicated DNS zone and valid edge certificates. Replace the UUID, credentials path and names in config/cloudflared.yml.example. Keep credentials on the server. Route only the required DNS names through the tunnel. Wildcard ingress alone creates no DNS records. Keep Host intact, enforce HTTPS at the edge, enable WebSockets and disable caching for discovery, API, Match and authentication. Verify that only one forwarded https scheme reaches the backend. Disable logging of credentials and query strings. The HTTP origin is loopback-only on the same host as cloudflared. Do not put an interactive browser challenge in front of game requests.

```sh
cloudflared tunnel --config /etc/cloudflared/config.yml ingress validate
cloudflared tunnel --config /etc/cloudflared/config.yml ingress rule https://ns.example.org/
```

Replace the example URL before testing. Verify the WebSocket upgrade and authenticated presence separately. [Published protocols](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/routing-to-tunnel/protocols/) and [WebSockets](https://developers.cloudflare.com/network/websockets/).

## Photon is separate

A published web tunnel does not expose a native Photon UDP listener. Use direct private LAN or VPN routes to NameServer 5058, Master 5055 and Game 5056. Align the client's NameServer and Luxon's advertised addresses with the same reachable network. Keep the gate on loopback. Leave region eu and matching app IDs. No tunnel is required for either Caddy profile.
