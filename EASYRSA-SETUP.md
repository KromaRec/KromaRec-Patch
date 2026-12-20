# Maintain the current LAN PKI

No reissuance or trust-store change is required for this investigation. Keep Easy-RSA 3.2.5, the existing independent Windows trust provisioning and the Caddy site. The profile uses a direct RSA 3072 / SHA-256 chain, root lifetime 3650 days, server 365 days and CRL 90 days. The two SANs are rec.test and *.rec.test. Keep the CA key on the protected signing host. Caddy needs the matching server key and certificate only. Never copy either private key into the project.

The LAN example uses illustrative file paths. Keep the existing backend on 127.0.0.1:8080, the HTTPS listener on 192.168.1.219:443 and the exact HTTP distribution point on port 80. The latter must serve the issuer-signed DER CRL without authentication or redirection. Only the public CRL belongs in the web directory. Maintain DNS for pki.rec.test and all services on the Windows PC (192.168.1.228). See config/backend-pairing.md.

## Read-only checks

Use a working directory containing copies of the public CA and server certificates. Verify the root fingerprint through an independent administrator channel.

```sh
openssl x509 -in ca.crt -noout -dates -fingerprint -sha256
openssl x509 -in server.crt -noout -dates -ext subjectAltName,keyUsage,extendedKeyUsage,crlDistributionPoints
openssl x509 -in server.crt -checkend 2592000 -noout
curl -fsS --noproxy '*' -D headers.txt http://pki.rec.test/kromarec.crl -o checked.crl
openssl crl -inform DER -in checked.crl -noout -issuer -lastupdate -nextupdate -CAfile ca.crt -verify
openssl crl -inform DER -in checked.crl -out checked.pem
for host in ns.rec.test api.rec.test; do
  openssl verify -purpose sslserver -verify_hostname "$host" -CAfile ca.crt -CRLfile checked.pem -crl_check server.crt || exit 1
done
```

Check for HTTP 200 and application/pkix-crl. Check the delivered leaf separately using Windows preflight in TLS-COMPATIBILITY.md. A cached CRL can hide an outage until nextUpdate. Do not clear the system cache to test this.

## Renewal

Monitor nextUpdate and both certificate expiry dates. Schedule CRL renewal well before expiry, for example on day 60, and immediately after revocation. On the existing CA host, from its Easy-RSA directory with the correct vars and PKI selected, use `./easyrsa --crl-days=90 gen-crl`. Verify the resulting pki/crl.pem issuer, signature and dates. Convert with `openssl crl -in pki/crl.pem -outform DER -out kromarec.crl`. Transfer only this public file to a staging path on the server. Verify before atomically replacing the served file and repeat the download checks. Avoid restoring older CRLs. Start leaf renewal at least 30 days early with the existing server profile, both SANs, server-auth usage and the same CDP. Check key pairing and validate the Caddy configuration before reloading. Plan any eventual CA rotation with the administrator in advance.

[Easy-RSA configuration](https://easy-rsa.readthedocs.io/en/latest/advanced/) · [Caddy certificate configuration](https://caddyserver.com/docs/caddyfile/directives/tls)
