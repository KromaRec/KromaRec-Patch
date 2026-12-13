"""Run real build path resolution from outside the source root, stopping at game validation."""
from pathlib import Path
import subprocess, shutil, tempfile
root = Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory() as work:
    base = Path(work)
    patch = base/"patch source"
    patch.mkdir()
    shutil.copytree(root/"config", patch/"config")
    for item in ["build.ps1","global.json"]:
        shutil.copy(root/item, patch)
    (patch/"game").mkdir()
    (patch/"scripts").mkdir()
    (patch/"scripts/Test-LocalGame.ps1").write_text("throw 'STOP_BEFORE_GAME'")
    for folder in ["KromaRecClient","../KromaRecClient","../custom client","../missing"]:
        client = (patch/folder).resolve()
        if folder != "../missing":
            shutil.copytree(root/"KromaRecClient/config", client/"config")
        cmd = ["pwsh","-NoProfile","-File",str(patch/"build.ps1"),"-GamePath","game"]
        if folder in ["../custom client","../missing"]: cmd.extend(["-ClientPath",folder])
        run = subprocess.run(cmd,cwd=base,capture_output=True,text=True)
        assert run.returncode
        if folder == "../missing":
            assert "Missing client" in run.stderr,run.stderr
        else:
            assert "STOP_BEFORE_GAME" in run.stderr and str(client) in run.stdout,(run.stdout,run.stderr)
        print("PASS |",folder)
    (patch/"config/https-8080.cfg").unlink()
    run = subprocess.run(cmd[:-2],cwd=base,capture_output=True,text=True)
    assert run.returncode and "https-8080.cfg" in run.stderr,run.stderr
    print("PASS | missing HTTPS profile caught before game validation")
