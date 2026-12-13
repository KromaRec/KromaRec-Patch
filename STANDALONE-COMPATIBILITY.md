> Historical evidence for earlier releases. For 0.6.0 see AUDIT.md and verification-0.6.0.md.

# Standalone compatibility

| Activity | Steam client needed by KromaRec? | Evidence |
| --- | --- | --- |
| Open Launcher settings, choose a folder, review local files and server status | No | Headless launcher tests, local directory fixtures and HTTPS integration |
| Sign in, fetch a KromaRec profile and log out | No | Real temporary 0.10.6 instance, TLS bridge and Linux test vault |
| Check a local installation for build and plugin installation | No | Local headers, pinned loader and generated proxy signatures. Fixture coverage and native limitations are in verification-0.5.2.md. |
| Verify an existing authorized installation against an existing trusted record | No | Manifest checks on synthetic files, real depot pending |
| Install or repair loader and patch | No active Steam session for local file operations | Requires verified inputs, genuine wrappers when compiling, or an approved compiled payload. Native deployment pending. |
| Generate missing IL2CPP wrappers | Requires an actual supported game start | BLOCKED on this worker |
| Run the 20230414 Steam build through Play | Yes | This branch calls the registered Steam launcher. Runtime BLOCKED. |
| Run the same game independently of Steam | Unverified | No documented supported path was found for this depot. Standalone gameplay is NOT TESTED. |

Having the files permits a local compatibility check. The build record, successful account sign-in and successful wire traffic cannot establish platform entitlement. If the registered folder differs, Play refuses the request. A separate official distribution would require its own documented launch path, identity evidence and matching interop before it could be classified as supported.
