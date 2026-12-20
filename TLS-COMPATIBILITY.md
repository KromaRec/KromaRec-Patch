# TLS compatibility and deployment

## Separate validation paths

The supplied 0.7.5 trace names BestHTTP.SecureProtocol.Org.BouncyCastle.Crypto.Tls and LegacyTlsAuthentication.NotifyServerCertificate. The failure occurs while the peer certificate is being handled. Upstream [BestHTTP documentation](https://besthttp-documentation.readthedocs.io/en/dev/7.GlobalTopics/HTTPS/) describes configurable certificate verification. It cannot identify this game's installed verifier or trust store. RecFlare's DisableTLSPinning.cs skips the callback. That would remove verification and is excluded. Its filename does not establish pinning.

The game may use a bundled root set, an application verifier, platform trust, or additional certificate requirements. Metadata inspection can locate member declarations only. There is no verified API here to add a root to this game's verifier while retaining all existing checks. Native TLS is untouched. The optional standalone client uses system trust, requests [online revocation checks](https://learn.microsoft.com/en-us/dotnet/api/system.net.security.sslclientauthenticationoptions.certificaterevocationcheckmode), checks for SAN and time validity and rejects every OS policy or chain error. Its diagnostic callback is scoped to the test handler. It cannot affect the game or the system.

[Microsoft's HRESULT reference](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-erref/705fb797-2175-4a90-b5a3-3918024b10b8) describes 0x80092012 as inability to check revocation. This alone neither proves revocation nor explains alert 90. A browser can have a different cache, revocation policy or chain. The presence of AIA does not prove that OCSP works. Check system time, certificate period, server-auth usage, SAN, intermediates, correct SNI and reachability of the issuer's revocation services. Serve the leaf and required intermediates. Keep the root in the verified trust store.

## Native evidence and trust boundary

[BestHTTP server validation](https://besthttp-documentation.readthedocs.io/en/dev/1.HTTP/AdvancedTopics/ServerCertificateValidation/) describes a per-request verifier. Replacing it could discard the game's policy. The upstream [HTTPS overview](https://besthttp-documentation.readthedocs.io/en/dev/7.GlobalTopics/HTTPS/) also describes connection reuse and provider selection. Neither identifies the active fork or version in this build. The mixed Org.BouncyCastle and BestHTTP.SecureProtocol namespaces are from the trace. [TLS 1.2 alerts](https://www.rfc-editor.org/rfc/rfc5246#section-7.2.2) distinguish user_canceled from unknown_ca. The fatal exception during certificate processing does not identify a root, revocation failure, pin or human action.

No verified native CA configuration API was available. There is no evidence ruling private trust in or out. The leaf reached a certificate handler, making total TCP or protocol negotiation failure less likely. The actual SNI, chain supplied to the game, parsing, compatibility with RSA/SHA-256, EKU policy, chain building, cached revocation data and additional application checks remain open. Direct signing avoids intermediate fetching. Absent AIA alone is insufficient to identify a fault. Compare the same hostnames using default and TLS 1.2 preflight and compare leaf fingerprints with the deployed certificate. Neither test emulates the native ClientHello.

The optional --expected-root-sha256 argument requires the last element of the OS-built chain to match an independently approved SHA-256 digest of the DER root. Existing OS trust, name, SAN, time and revocation checks must still pass. This can only narrow trust in the standalone test. It cannot grant game trust. The optional --tls12 switch restricts only this test process to TLS 1.2. Omit both for the original preflight. There are no new plugin fields.

## Local HTTPS

Use config/Caddyfile.lan.example and the strict backend settings in config/backend-pairing.md. Caddy loads the existing Easy-RSA leaf and key explicitly. Keep the current CA and CRL. See EASYRSA-SETUP.md. Obtain the current root's SHA-256 fingerprint independently from the server administrator. On the server, using the actual public root certificate path, run `openssl x509 -in ca.crt -noout -fingerprint -sha256`. Never transfer the CA private key. Compare the fingerprint with the authorized CA before any administrator-managed provisioning. This package installs no roots.

On Windows the following read-only check expects 64 hexadecimal digits, without separators. Review the script before running it.

```powershell
$fingerprint = (Read-Host 'Verified root SHA256').Replace(':','').Trim()
.\scripts\Get-TrustedRoot.ps1 -Sha256 $fingerprint
Resolve-DnsName ns.rec.test
Test-NetConnection ns.rec.test -Port 443
curl.exe --noproxy "*" -v https://ns.rec.test/ -o NUL
curl.exe --noproxy "*" -v https://api.rec.test/api/gameconfigs/v1/all -o NUL
dotnet run --project .\tests\Checks.csproj -- .\config\https.cfg --expected-root-sha256 $fingerprint
if ($LASTEXITCODE -ne 0) { throw 'Default TLS preflight failed' }
dotnet run --project .\tests\Checks.csproj -- .\config\https.cfg --tls12 --expected-root-sha256 $fingerprint
if ($LASTEXITCODE -ne 0) { throw 'TLS 1.2 comparison failed' }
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

## 0.7.6 native policy

The 0.7.5 report exposes CustomCertificateVerifyer, DefaultCertificateVerifyer, UseAlternateSSL, UseAlternateSSLDefaultValue and LegacyTlsAuthentication.verifyer. It also exposes IsValid with a native URI and a reference array of X509CertificateStructure. The generated interface derives directly from Il2CppObjectBase. Its CLR type cannot identify its implementation. In debug mode 0.7.6 resolves the native class through ObjectClass and the Il2CppInterop class metadata accessors with the proxy kept alive. It compares live verifier pointers without logging them. The original handler, certificate callback, transport and global manager are left intact.

A setter can replace an active policy. No reported API adds a root to that policy. Generic BouncyCastle TrustAnchor and X509Store types alone establish no such link. A second OS connection, a successful managed preflight or a matching certificate digest cannot authorize the game's session. Switching UseAlternateSSL could change certificate policy and SNI and reuse existing pooled connections. The reported signatures do not establish equivalent validation, online revocation or application pin enforcement for that route. No such switch is exposed. RecFlare's DisableTLSPinning.cs skips the native certificate handler and is excluded.

No native CA integration has been demonstrated. No claim is made that the client categorically rejects private CAs. If the class exposes a supported way to extend trust, restrict it to the explicitly configured authority and separately authorized service origins. Require the original policy, SAN, validity, chain and revocation checks to succeed on each live connection. Never reinterpret an unknown verifier failure as a missing root. Leave the existing PKI intact.
