"""Test the actual installer staging with the pinned loader and disposable fixture inputs."""
import configparser
import hashlib
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

root = Path(__file__).resolve().parents[1]
loader = Path(sys.argv[1]).resolve()

def sha(data):
    return hashlib.sha256(data).hexdigest()

iss = (root / "KromaRecClient/KromaRecSetup.iss").read_text()
assert re.search(r"^AppVersion=0\.5\.2$", iss, re.M)
assert r'Source: "stage\installed.sha256"; DestDir: "{app}\KromaRec-backups"' in iss
assert "BeforeInstall: BackupPatch; AfterInstall: VerifyInstalledPatch" in iss
assert "AfterInstall: VerifyReceipt" in iss and "previous.sha256" in iss
assert "AppendDefaultDirName=no" in iss and "DefaultDirName={code:ExistingGame}" in iss
assert "[Icons]" not in iss and "Get-Game.ps1" not in iss
defaults = dict(re.findall(r"((?:Backend|Photon)Page\.Values\[\d+\]) := '([^']*)';", iss))
expr = iss.split("  Cfg := ", 1)[1].split(";", 1)[0]
chunks = []
for token in re.split(r"\s*\+\s*", expr):
    if token.startswith("'") and token.endswith("'"):
        chunks.append(token[1:-1])
    elif re.fullmatch(r"(?:#13#10)+", token):
        chunks.append("\n" * token.count("#10"))
    else:
        chunks.append(defaults[token])
wizard = configparser.ConfigParser()
wizard.optionxform = str
wizard.read_string("".join(chunks))
for directory in (root, root / "KromaRecClient"):
    config = configparser.ConfigParser()
    config.optionxform = str
    config.read(directory / "config/net.kromarec.patch.cfg")
    assert config == wizard

with tempfile.TemporaryDirectory() as temp:
    work = Path(temp)
    client = work / "client"
    shutil.copytree(root / "KromaRecClient", client, ignore=shutil.ignore_patterns("stage", "Output"))
    project = work / "fixture"
    project.mkdir()
    shutil.copy(root / "global.json", project)
    (project / "fixture.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
        '<TargetFramework>net6.0</TargetFramework><AssemblyName>KromaRec.Patch</AssemblyName>'
        '<Version>0.5.2</Version></PropertyGroup></Project>')
    (project / "Marker.cs").write_text("internal class InstallerTestFixture {}")
    subprocess.run(["dotnet", "build", "-c", "Release"], cwd=project, check=True)
    dll = project / "bin/Release/net6.0/KromaRec.Patch.dll"
    manifest = work / "manifest.txt"
    header = "Content Manifest for Depot 471711\nManifest ID / date : 6426603215211043630 / test\n"
    rows = []
    for name in ("RecRoom.exe", "GameAssembly.dll", "UnityPlayer.dll", "RecRoom_Data/il2cpp_data/Metadata/global-metadata.dat"):
        file = work / "depot" / name
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_bytes(name.encode())
        rows.append(f"{file.stat().st_size} 1 {hashlib.sha1(file.read_bytes()).hexdigest()} 0 {name}")
    manifest.write_text(header + "\n".join(rows))
    def run(script, *args, ok=True):
        result = subprocess.run(["pwsh", "-NoProfile", "-File", str(script), *map(str, args)],
                                capture_output=True, text=True, timeout=100)
        if (result.returncode == 0) != ok:
            raise RuntimeError(result.stdout + result.stderr)
        return result.stdout.strip() if ok else result.stdout + result.stderr
    def identity():
        return run(root / "scripts/Test-DepotIdentity.ps1", "-ManifestPath", manifest, "-GamePath", work / "depot")
    def stage(archive, ok=True):
        run(client / "scripts/Build-Installer.ps1", "-PatchDll", dll, "-DepotManifest", manifest,
            "-BepInExZip", archive, "-StageOnly", ok=ok)
    assert identity() == "DEPOT_CORE_FILES_MATCH"
    def rejected_build(expected):
        game = work / "depot"
        def snapshot():
            return {p: sha(p.read_bytes()) for p in game.rglob("*") if p.is_file()}
        before = snapshot()
        message = run(root / "build.ps1", "-GamePath", game, "-ManifestPath", manifest, ok=False)
        assert expected in message and snapshot() == before, message
    trusted = work / "depot/manifest_471711_6426603215211043630.txt"
    shutil.copy(manifest, trusted)
    assert "BepInEx" in run(root / "build.ps1", "-GamePath", work / "depot", ok=False)
    rejected_build("BepInEx")
    with zipfile.ZipFile(loader) as archive:
        for entry in archive.namelist():
            if entry.startswith("BepInEx/core/"):
                archive.extract(entry, work / "depot")
    rejected_build("Missing Interop")
    interop = work / "depot/BepInEx/interop"
    interop.mkdir()
    shutil.copy(dll, interop / "Assembly-CSharp.dll")
    rejected_build("Invalid generated")
    (work / "depot/UnityPlayer.dll").write_bytes(b"modified")
    rejected_build("MISMATCH")
    assert identity() == "MISMATCH"
    stage(loader)
    out = client / "stage"
    assert (out / "installed.sha256").read_text().strip() == "0.5.2 " + sha(dll.read_bytes())
    marker = out / "previous-stage"
    marker.write_text("preserved")
    run(client / "scripts/Build-Installer.ps1", "-PatchDll", dll, "-DepotManifest", manifest,
        "-BepInExZip", loader, "-Iscc", work / "missing-compiler", ok=False)
    assert marker.read_text() == "preserved"
    lines = (out / "loader.sha256").read_text().splitlines()
    entries = (out / "loader-files.iss").read_text().splitlines()
    assert len(set(entries)) == len(lines) == len(entries)
    staged = set()
    with zipfile.ZipFile(loader) as archive:
        for line in lines:
            checksum, winpath = line.split(" ", 1)
            path = winpath.replace("\\", "/")
            assert checksum.lower() == sha((out / "loader" / path).read_bytes()) == sha(archive.read(path))
            dest = "{app}" + ("\\" + winpath.rsplit("\\", 1)[0] if "/" in path else "")
            assert f'Source: "stage\\loader\\{winpath}"; DestDir: "{dest}"; Flags: ignoreversion; Check: InstallLoader' in entries
            staged.add(path)
        assert staged == {n for n in archive.namelist() if not n.endswith("/") and
                          ("/" in n or n in {"winhttp.dll", ".doorstop_version", "doorstop_config.ini"})}
    assert sha(dll.read_bytes()).upper() in (out / "checksums.iss").read_text()
    corrupt = work / "wrong.zip"
    corrupt.write_bytes(b"fixture")
    stage(corrupt, ok=False)
    manifest.write_text(header + "Content Manifest for Depot 123\n" + "\n".join(rows))
    assert identity() == "INVALID_RECORD"
    stage(loader, ok=False)
    assert sha((out / "KromaRec.Patch.dll").read_bytes()) == sha(dll.read_bytes())
    print(f"PASS | installer defaults, depot identity, {len(entries)} hashes/destinations and rejection paths")
