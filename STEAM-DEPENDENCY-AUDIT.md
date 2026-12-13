> Historical evidence for earlier releases. For 0.6.0 see AUDIT.md and verification-0.6.0.md.

# Steam dependency audit • 2026-12-10

The audit covers Patch 0.5.1 and 0.5.2, the shipped KromaRecClient scripts and Inno project, Launcher 0.3.0 source and the supplied KromaRec 0.10.6 sources. The proprietary binary and generated game assemblies were unavailable. Prior Windows evidence in KromaRecClient/STEAM-STARTUP.md reports a Steam initialization failure. That message alone cannot identify the failing native call.

| Surface | Classification | Disposition |
| --- | --- | --- |
| Steam app 471710 Play, licensing and platform initialization | Mandatory platform requirement for the retained Steam launch path | Require the registered authorized folder and real platform context. Preserve Steam and game checks. The exact native call sequence is unverified. |
| Steamworks interfaces inside the game, DRM details and initialization order | Unverified dependency | No binary inspection or instrumented game run. No substitutions. |
| Depot 471711 manifest 6426603215211043630 | Optional build identification | Only an explicitly provided export enables the four-file verification. The local build, installer packaging and Launcher installation also work with the technical checks alone. File matching does not grant an entitlement. |
| Steam library and appmanifest search | Optional platform integration | A saved path wins. Local candidates are checked first. Only the fallback and Play consult the Windows Steam registration. Duplicated registry lookup and speculative Steam directory guesses were removed from game.rs. |
| Steam process enumeration during diagnostics | Unnecessary KromaRec dependency | Test-PlatformStartup.ps1 checks the process only on -IncludeSteam. A provided game log can still report an initialization error. |
| Direct Screen and VR launch shortcuts | Unnecessary KromaRec dependency | Removed from new Setup packages. They did not verify the registered platform context. No claim of supported standalone VR. |
| DepotDownloader and Steam login for acquisition | Optional platform integration | Get-Game.ps1 is separate. No implicit invocation by build, setup or launcher. A trusted existing export can be reused locally. |
| Authentication, profile, session, friends, presence, party, invitations, matchmaking | Replaceable application-level functionality | KromaRec HTTP and SignalR cover the tested subset. The patch and backend have no Steamworks SDK linkage in the reviewed production sources. |
| Steam social graph, achievements, Rich Presence, overlay and SteamVR | Unverified dependency inside the game | No direct KromaRec implementation or SDK reference found. Native availability and coupling remain unknown. No achievements or overlay replacement was implemented. |
| Steam App ID environment, platform files or platform credentials | Unnecessary KromaRec dependency | None required by the management logic. RECROOM_PATH is a local directory hint. The launcher does not set Steam App ID variables. KR_TEST_STEAM is a non-Windows library lookup fixture. |
| Native Steam error reporting | Optional platform integration | Diagnostics report selected stages. Failure of Play does not disable configuration, account review, repair or server checks. |

## Primary references

Valve documents the client and active account license requirements for Steamworks initialization. The publisher announced closure on June 1, 2026. Neither reference documents a supported platform-free mode for this particular Steam depot. Availability of a historical download and launch authorization must be established separately.

- [Valve Steamworks API initialization](https://partner.steamgames.com/doc/sdk/api#SteamAPI_Init)
- [Rec Room publisher announcements](https://steamcommunity.com/app/471710/announcements/)
- [Rec Room terms and service notice](https://recroom.com/terms-of-service)

The repeatable tests/platform_boundaries.py scan covers selected source patterns, version consistency and acquisition isolation. It cannot establish the absence of dependencies in proprietary binaries.
