"""Check packaging and integration boundaries without a local game or Steam client."""
from pathlib import Path
import re
import json

root = Path(__file__).resolve().parents[1]
launcher = root / "launcher"
production = [root / "Plugin.cs", *root.glob("Patches/*.cs"), *root.glob("Integration/*.cs")]
project = root / "KromaRec-Patch.csproj"
for file in [project, *production]:
    assert not re.search(r"steamworks|steam_api|SteamAPI_|SteamAppId|SteamGameId|steam_appid\.txt",
                         file.read_text(), re.I), file
assert "<Version>0.5.5</Version>" in project.read_text()
assert '"0.5.5"' in (root / "Plugin.cs").read_text()
embedded = re.findall(r'include_bytes!\("\.\./\.\./([^"]+)"\)', (launcher / "src/patch_source.rs").read_text())
assert sorted(embedded) == sorted(p.relative_to(root).as_posix() for p in
                                    [*production, project, root / "global.json"])
assert len(json.loads((root / "scripts/loader-core-sha256.json").read_text())) == 7
assert 'pub const VERSION: &str = "0.5.5"' in (launcher / "src/install.rs").read_text()
assert "0.5.5.0" in (root / "build.ps1").read_text()
for file in (launcher / "src").glob("*.rs"):
    if file.name != "platform.rs":
        assert not re.search(r"Valve\\\\Steam|steam\.exe|-applaunch|appmanifest_471710", file.read_text(), re.I), file
for file in (root / "build.ps1", root / "KromaRecClient/KromaRecSetup.iss",
             root / "KromaRecClient/scripts/Build-Installer.ps1"):
    assert "Get-Game.ps1" not in file.read_text()
print("PASS | version alignment, acquisition isolation, platform boundaries and embedded compile inputs")

for path, entries in {
    "Plugin.cs": ['"NameServerHost", "192.168.1.219"', '"NameServerPort", 5058', '"Region", "eu"'],
    "launcher/ui/main.slint": ['photon-host: "192.168.1.219"', 'photon-port: "5058"', 'photon-region: "eu"'],
    "KromaRecClient/KromaRecSetup.iss": ["PhotonPage.Values[0] := '192.168.1.219'", "PhotonPage.Values[1] := '5058'", "PhotonPage.Values[2] := 'eu'"],
}.items():
    source = (root / path).read_text()
    assert all(entry in source for entry in entries), path
print("PASS | European Photon defaults")
