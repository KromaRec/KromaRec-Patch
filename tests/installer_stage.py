"""Test the actual installer staging with the pinned loader and disposable fixture inputs."""
import configparser
import hashlib
from pathlib import Path
import re
import shutil
import subprocess
import sys
import struct
import tempfile
import zipfile

root = Path(__file__).resolve().parents[1]
loader = Path(sys.argv[1]).resolve()

def sha(data):
    return hashlib.sha256(data).hexdigest()

iss = (root / "KromaRecClient/KromaRecSetup.iss").read_text()
assert re.search(r"^AppVersion=0\.5\.4$", iss, re.M)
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
    shutil.copytree(root / "scripts", work / "scripts")
    project = work / "fixture"
    project.mkdir()
    shutil.copy(root / "global.json", project)
    (project / "fixture.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
        '<TargetFramework>net6.0</TargetFramework><AssemblyName>KromaRec.Patch</AssemblyName>'
        '<Version>0.5.4</Version></PropertyGroup></Project>')
    (project / "Marker.cs").write_text("internal class InstallerTestFixture {}")
    subprocess.run(["dotnet", "build", "-c", "Release"], cwd=project, check=True)
    dll = project / "bin/Release/net6.0/KromaRec.Patch.dll"
    manifest = work / "manifest.txt"
    header = "Content Manifest for Depot 471711\nManifest ID / date : 6426603215211043630 / test\n"
    rows = []
    # Header-only fixtures exercise the local reader without emulating a game.
    pe = bytearray(256)
    struct.pack_into("<H", pe, 0, 0x5a4d)
    struct.pack_into("<I", pe, 60, 128)
    struct.pack_into("<IH", pe, 128, 0x4550, 0x8664)
    struct.pack_into("<H", pe, 152, 0x20b)
    unity = bytearray(64)
    struct.pack_into(">I", unity, 8, 22)
    unity[48:60] = b"2020.3.33f1\0"
    managers = work / "depot/RecRoom_Data/globalgamemanagers"
    managers.parent.mkdir(parents=True)
    managers.write_bytes(unity)
    for name in ("RecRoom.exe", "GameAssembly.dll", "UnityPlayer.dll", "RecRoom_Data/il2cpp_data/Metadata/global-metadata.dat"):
        file = work / "depot" / name
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_bytes(struct.pack("<II", 0xfab11baf, 27) if name.endswith(".dat") else pe)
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
    def stage(archive, ok=True, strict=True):
        run(client / "scripts/Build-Installer.ps1", "-PatchDll", dll,
            *(["-DepotManifest", manifest] if strict else []), "-BepInExZip", archive, "-StageOnly", ok=ok)
    assert identity() == "DEPOT_CORE_FILES_MATCH"
    def rejected_build(expected, strict=False):
        game = work / "depot"
        def snapshot():
            return {p: sha(p.read_bytes()) for p in game.rglob("*") if p.is_file()}
        before = snapshot()
        message = run(root / "build.ps1", "-GamePath", game, *(["-ManifestPath", manifest] if strict else []), ok=False)
        assert expected in message and snapshot() == before, message
    reader = root / "scripts/Test-LocalGame.ps1"
    game = work / "depot"
    def validate(ok=True):
        return run(reader, "-GamePath", game, ok=ok)
    validate()
    exe = game / "RecRoom.exe"
    for offset, msg in [(0, "DOS header"), (60, "PE offset"), (132, "AMD64"), (152, "PE32+")]:
        broken = pe.copy()
        broken[offset:offset+4] = bytes(4)
        exe.write_bytes(broken)
        assert msg in validate(ok=False)
    exe.write_bytes(pe)
    managers.write_bytes(unity[:48] + b"2020.3.34f1\0")
    assert "2020.3.33f1" in validate(ok=False)
    managers.write_bytes(unity)
    metadata = game / "RecRoom_Data/il2cpp_data/Metadata/global-metadata.dat"
    metadata.write_bytes(struct.pack("<II", 0xfab11baf, 29))
    assert "metadata version" in validate(ok=False)
    metadata.write_bytes(struct.pack("<II", 0xfab11baf, 27))
    # No implicit lookup, even for an invalid nearby record.
    (game / "manifest_471711_6426603215211043630.txt").write_text("invalid")
    rejected_build("BepInEx")
    rejected_build("BepInEx", strict=True)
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
    rejected_build("MISMATCH", strict=True)
    assert identity() == "MISMATCH"
    stage(loader, strict=False)
    loose = (client / "stage/checksums.iss").read_text().splitlines()
    assert loose == [f'#define PatchSHA256 "{sha(dll.read_bytes()).upper()}"'], loose
    for name in ("Test-LocalGame.ps1", "Test-InteropBindings.ps1", "loader-core-sha256.json"):
        assert (client / "stage" / name).read_bytes() == (root / "scripts" / name).read_bytes()
    stage(loader)
    out = client / "stage"
    assert (out / "installed.sha256").read_text().strip() == "0.5.4 " + sha(dll.read_bytes())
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
