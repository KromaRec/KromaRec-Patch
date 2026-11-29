# Configuration

Edit `BepInEx/config/net.kromarec.patch.cfg` as BepInEx INI with unquoted values. Restart after editing. [Example config](config/net.kromarec.patch.cfg).

| Key | Example | Meaning |
| --- | --- | --- |
| `General.Enabled` | `true` | Enables KromaRec hooks for this game process. |
| `General.Debug` | `false` | Enables allowlisted startup and account routes, HTTP result codes, numeric room and instance IDs, and generic Unity scene diagnostics. |
| `Backend.BaseUrl` | `https://ns.rec.test` | HTTPS discovery origin. Discovery advertises the individual service URLs. |
| `Backend.MatchUrl` | `https://match.rec.test` | Optional. Leave empty to read Matchmaking from the validated HTTPS directory. A configured value must match the advertised origin including port. |
| `Photon.NameServerHost` | `127.0.0.1` | Luxon NameServer DNS name or IPv4 address. Use the address reachable from this Windows machine. |
| `Photon.NameServerPort` | `5058` | UDP port. |
| `Photon.Region` | `us` | Lowercase region matching both KromaRec and Luxon. |
| `Photon.RealtimeAppId` | `7a6eafd9-8a49-47bd-98da-c743525a3e72` | The same lowercase Realtime UUID as `KROMAREC_PHOTON_REALTIME_APP_ID`. |
| `Analytics.DisableTelemetry` | `true` | Enables RecFlare's managed filters and attempts Unity's opt-out. Native Unity telemetry may still run. |

For 0.10.1, put a trusted HTTPS reverse proxy in front of the loopback Rust listener. Configure DNS and trusted certificates for discovery and every advertised service name. Preserve Host and WebSocket upgrades. Keep the gate private. Chat and Voice App IDs are empty in Phase 1. JWT signing keys stay on the server.

The preview uses the Photon settings for ticket validation and the authentication guard. For a test run set `Debug = true` under `[General]`. Leave session tokens out of the config.
