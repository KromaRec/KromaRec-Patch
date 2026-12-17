# Developer handoff

The registry of source files and SHA-256 values comes from cdfdf36985cc6383715db9b157fa03a7533a9b78. See MODIFIED-FILES.txt for the delta. No backend, installation, trust-store or remote repository changes were made.

The next decisive evidence is an actual 0.7.3 Windows run with a trusted, revocation-checkable certificate and diagnostics off first. Confirm directory acceptance before evaluating later URI messages. If an OS-valid certificate fails only in the game, compare the served chain and application verifier declarations. Investigate a documented per-application trust API only if the installed implementation supports preserving its full validation and authorization. A name in a generated wrapper is insufficient. Leave the removed observers out.

The main entry points are Plugin.cs, Patches/SendRequestPatch.cs, Integration/ServiceDirectory.cs and the unchanged Patches/TicketAuth.cs. The managed preflight and certificate reporter live under tests and are excluded from the plugin project. HTTP error callback delivery, stale generations, origin drift and invalid directories have offline regression cases. A valid OS check still needs separate WSS and native testing.

Review README.md for exact commands. Test the public DNS profile on LAN or VPN first. No additional backend release is needed based on current evidence.
