# Developer handoff · 0.7.5

Start with README.md and EASYRSA-SETUP.md. Keep the present LAN deployment and collect native-evidence-075.txt first. Follow NATIVE-TESTING.md on the authorized game PC.

| Evidence | Decision |
| --- | --- |
| OS default passes but TLS 1.2 fails | Inspect server negotiation and served chain for that protocol before drawing conclusions about the verifier. |
| Both pass but native alert 90 persists | Compare TLS TYPE, TLS FIELD and TLS MEMBER declarations with the game's supported verifier configuration. Seek the verifier's own rejection reason through supported logs. Do not replace its policy. |
| Native directory accepted but API absent | Compare callback outcome, thread IDs and first URI error with server receipt. Investigate service initialization separately. |
| Startup works but exit errors remain | Record exception ordering, exit status, Windows fault details and authorized two-client results separately. |

Return only reviewed signatures, fixed event labels, certificate status flags and method/status counts. No private keys, login material, raw logs or game binaries. The first release gate remains a genuine 0.7.5 handshake and HTTP 200 with all service origins accepted. A successful alternative public deployment would still leave private trust unresolved.
