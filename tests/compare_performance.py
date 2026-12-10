"""Compare the same managed workload against an extracted 0.5.1 source tree."""
from pathlib import Path
import shutil
import statistics
import subprocess
import sys
import tempfile

current = Path(__file__).resolve().parents[1]
previous = Path(sys.argv[1]).resolve()
marker = 'if (args.Length == 1 && args[0] == "--measure-cache")'
program = (current / "tests/Program.cs").read_text()
benchmark = program[program.index('if (args.Length == 1 && args[0] == "--measure-stale")'):program.index(marker)]

with tempfile.TemporaryDirectory() as tmp:
    for label, source in [("0.5.1", previous), ("0.5.2", current)]:
        dest = Path(tmp) / label
        dest.mkdir()
        shutil.copy(source / "global.json", dest)
        for sub in ["tests", "Integration", "Patches"]:
            shutil.copytree(source / sub, dest / sub, ignore=shutil.ignore_patterns("bin", "obj", "__pycache__"))
        if source == previous:
            test = dest / "tests/Program.cs"
            original = test.read_text()
            assert marker in original and "--measure-stale" not in original
            test.write_text(original.replace(marker, benchmark + marker))
        subprocess.run(["dotnet", "build", "tests/ProtocolChecks.csproj", "-c", "Release"], cwd=dest, check=True)
        def measure(mode):
            return subprocess.check_output(["dotnet", "tests/bin/Release/net6.0/ProtocolChecks.dll",
                                             "--measure-" + mode], text=True, cwd=dest).splitlines()
        samples = [s.split() for s in measure("stale") if s.startswith("stale ")]
        assert len(samples) == 5
        print(label, "stale samples (count, decodes, ms, allocated bytes)", [s[1:] for s in samples])
        print(label, "stale medians", [statistics.median(float(s[i]) for s in samples) for i in (2, 3, 4)])
        reads = [s.split() for _ in range(5) for s in measure("cache") if s.startswith("1000000 reads")]
        assert len(reads) == 5
        print(label, "cache median ms and bytes", [statistics.median(float(s[i]) for s in reads) for i in (2, 4)])
