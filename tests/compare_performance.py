"""Measure identical managed discovery workloads on extracted 0.5.9 and 0.6.0 trees."""
from pathlib import Path
import shutil
import statistics
import subprocess
import sys
import tempfile

current = Path(__file__).resolve().parents[1]
previous = Path(sys.argv[1]).resolve()
harness = """
using System;
using System.IO;
using System.Diagnostics;
using RecNetPlugin;
var settings = ClientSettings.Parse("http://ns.rec.test:8080", "", "192.168.1.219", 5058, "eu", "7a6eafd9-8a49-47bd-98da-c743525a3e72");
var bytes = File.ReadAllBytes("services.json");
var clock = new Stopwatch();
for (var sample = 0; sample < 8; sample++)
{
    long initial = GC.GetAllocatedBytesForCurrentThread();
    clock.Restart();
    for (int i = 0; i < 2000; i++)
        if (DIRECTORY.ReadBytes(bytes, settings, out _)?.Api.Port != 8080) throw new Exception();
    clock.Stop();
    long allocated = GC.GetAllocatedBytesForCurrentThread() - initial;
    if (sample > 0) Console.WriteLine($"{clock.Elapsed.TotalMilliseconds:F3} {allocated}");
}
"""
with tempfile.TemporaryDirectory() as work:
    for label, src, typ in [("0.5.9", previous, "StartupTrace"), ("0.6.0", current, "ServiceDirectory")]:
        out = Path(work)/label
        out.mkdir()
        for f in ["global.json", "Integration/ClientSettings.cs", "Integration/"+typ+".cs"]:
            shutil.copy(src/f, out)
        shutil.copy(current/"config/local-services.json", out/"services.json")
        (out/"Perf.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net6.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>')
        (out/"Program.cs").write_text(harness.replace("DIRECTORY",typ))
        subprocess.run(["dotnet","build","-c","Release"],cwd=out,check=True)
        samples = subprocess.check_output(["dotnet","bin/Release/net6.0/Perf.dll"],cwd=out,text=True).splitlines()
        assert len(samples)==7
        print(label,"median ms per 2000 maps",statistics.median(float(s.split()[0].replace(",", ".")) for s in samples),
              "bytes per map",statistics.median(int(s.split()[1]) for s in samples)/2000,flush=True)
