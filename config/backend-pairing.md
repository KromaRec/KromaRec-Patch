# Pairing the LAN profiles with 0.10.9

These are edits to the corresponding backend example, not complete server configurations. Retain private database, signing, gate and account settings. Keep the gate on loopback. Use one listener per address and port.

## https.cfg

Use config/server.env.example on the server. With Caddy on the same machine, use these values.

```ini
KROMAREC_DOMAIN=rec.test
KROMAREC_NETWORK_MODE=https-proxy
KROMAREC_HTTPS_PORT=443
KROMAREC_BIND=127.0.0.1:8080
KROMAREC_DISCOVERY_PROFILE=recflare
KROMAREC_PHOTON_REGION=eu
```

Caddy must listen on the LAN address on 443 with a certificate trusted for the service names. Preserve Host, terminate TLS, forward X-Forwarded-Proto https and proxy to the loopback HTTP listener. For external 8443 change the listener, KROMAREC_HTTPS_PORT and the discovery URL to https://ns.rec.test:8443 together. Do not send TLS directly to the plain backend listener. Prefer your controlled DNS domain and publicly trusted certificates for deployment.

## local-http.cfg

Use config/local-http.env.example with the development PC address allowed by KROMAREC_HTTP_CLIENT. The server address below is the LAN example. Limit access to the isolated test network.

```ini
KROMAREC_DOMAIN=rec.test
KROMAREC_NETWORK_MODE=local-http
KROMAREC_BIND=192.168.1.219:8080
KROMAREC_DISCOVERY_PROFILE=recflare
KROMAREC_PHOTON_REGION=eu
```

The recflare profile supplies the upstream 36 names. Use minimal to compare the 33-name response with all other settings unchanged. The extra three hosts have no telemetry receivers. Neither profile is known to fix the native constructor. Keep the same domain and public port on all service origins. Do not combine local-http and https-proxy settings in the same process.
