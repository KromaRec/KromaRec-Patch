# KromaRec 0.5.2 architecture

## Installation and launch

Launcher 0.3.0 in launcher/ is the management interface. Rust compiles the root project inputs into the launcher with include_bytes!. A single copy of each C# source serves the launcher and the root build. Settings store local paths, server selection and appearance. Build, Setup and Launcher share a read-only PowerShell compatibility check. An explicitly supplied depot record adds four file fingerprints. Launcher writes the embedded reader to a temporary directory for each user-initiated check. Installation checks the pinned BepInEx archive, verifies existing loader components and backs up changed plugin bytes by digest. Setup offers a separate prebuilt deployment route. Acquisition is an explicit operator action.

Only the platform adapter resolves Steam libraries and submits the verified Play request. The selected folder must equal the platform registration. The optional close-after-launch setting observes the selected executable for up to 40 seconds. There is no persistent Steam watcher. Launcher actions use bounded network timeouts and short-lived work threads.

## Server and account paths

HTTPS discovery provides separate service origins. Launcher checks the configured server and reviews authentication destinations before credentials are submitted. It stores an access credential in the Windows user vault keyed to the four service origins. Passwords are cleared from UI fields. The Linux test vault is process-local. Game authentication and refresh use the game's HTTP path. There is no launcher-to-game credential transfer.

The plugin observes BestHTTP discovery, account transitions and connection-info. The directory epoch, session lifetime and ticket generation serve distinct purposes. Rediscovery retains previous trusted origins for observing account transitions and pauses capture. A late response exits before decoding when obsolete and still forwards the original callback once. Commit-time checks protect changes that occur during parsing. Initial authentication requires an eligible encrypted NameServer peer. The Photon SDK owns Master and Game handoffs. KromaRec and Luxon decide admission, membership and revocation.

Friends, profiles, party invitations, presence and room operations use the configured backend's implemented routes. Existing game requests and SignalR traffic stay with their original client. Native behavior depends on the game calling the supported contracts. There is no additional plugin HTTP client, telemetry SDK, polling loop or background service.
