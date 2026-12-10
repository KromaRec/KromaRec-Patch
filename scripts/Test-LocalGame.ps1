[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GamePath,
    [switch]$RequireInterop
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $GamePath -PathType Container)) { throw 'Select the existing game directory.' }

# Read only the fields needed for compatibility, even for large game files.
foreach ($name in @('RecRoom.exe','GameAssembly.dll','UnityPlayer.dll')) {
    $stream = [IO.File]::OpenRead((Join-Path $GamePath $name))
    $r = [IO.BinaryReader]::new($stream)
    try {
        if ($r.ReadUInt16() -ne 0x5a4d) { throw "Invalid DOS header in $name." }
        $stream.Position = 60
        $offset = $r.ReadInt32()
        if ($offset -lt 64 -or $offset -gt $stream.Length - 26) { throw "Invalid PE offset in $name." }
        $stream.Position = $offset
        if ($r.ReadUInt32() -ne 0x4550 -or $r.ReadUInt16() -ne 0x8664) { throw "Expected an AMD64 PE in $name." }
        $stream.Position = $offset + 24
        if ($r.ReadUInt16() -ne 0x20b) { throw "Expected PE32+ in $name." }
    } finally { $r.Dispose() }
}
$stream = [IO.File]::OpenRead((Join-Path $GamePath 'RecRoom_Data/il2cpp_data/Metadata/global-metadata.dat'))
$r = [IO.BinaryReader]::new($stream)
try {
    # IL2CPP metadata sanity marker 0xFAB11BAF.
    if ($r.ReadUInt32() -ne 4205910959 -or $r.ReadUInt32() -ne 27) {
        throw 'Expected IL2CPP metadata version 27.'
    }
} finally { $r.Dispose() }
$stream = [IO.File]::OpenRead((Join-Path $GamePath 'RecRoom_Data/globalgamemanagers'))
$r = [IO.BinaryReader]::new($stream)
try {
    $stream.Position = 8
    if ($r.ReadUInt32() -ne 0x16000000) { throw 'Expected Unity serialized file format 22.' }
    $stream.Position = 48
    $expected = "2020.3.33f1" + [char]0
    if ([Text.Encoding]::ASCII.GetString($r.ReadBytes($expected.Length)) -cne $expected) {
        throw 'Expected Unity 2020.3.33f1 in globalgamemanagers.'
    }
} finally { $r.Dispose() }
if (!$RequireInterop) { return }
$core = Join-Path $GamePath 'BepInEx/core'
$hashes = Get-Content -Raw -LiteralPath "$PSScriptRoot/loader-core-sha256.json" | ConvertFrom-Json
foreach ($item in $hashes.PSObject.Properties) {
    $file = Join-Path $core $item.Name
    if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-FileHash -LiteralPath $file).Hash -ne $item.Value) {
        throw "Missing or mismatched BepInEx pre.2 dependency $($item.Name)."
    }
}
Write-Verbose 'Checking generated Interop bindings.'
Add-Type -Path (Join-Path $core 'Mono.Cecil.dll')
$httpFound = $false
foreach ($name in @('Assembly-CSharp','PhotonRealtime','Photon3Unity3D')) {
    $file = Join-Path $GamePath "BepInEx/interop/$name.dll"
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing Interop $name.dll. Generate wrappers for this installation first." }
    try { $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file) }
    catch { throw "Cannot read managed metadata in $name.dll. Regenerate Interop for this installation." }
    try {
        if ($assembly.Name.Name -cne $name -or $assembly.MainModule.AssemblyReferences.Name -cnotcontains 'Il2CppInterop.Runtime') {
            throw "Invalid generated Interop proxy $name.dll."
        }
        & "$PSScriptRoot/Test-InteropBindings.ps1" -Assembly $assembly -Name $name
        if ($assembly.MainModule.GetType('BestHTTP.HTTPManager')) {
            & "$PSScriptRoot/Test-InteropBindings.ps1" -Assembly $assembly -Name BestHTTP
            $httpFound = $true
        }
    } finally { $assembly.Dispose() }
}

# BestHTTP can be emitted into a separate proxy assembly. Read metadata without loading game code.
if (!$httpFound) {
    $interop = Join-Path $GamePath 'BepInEx/interop'
    $others = Get-ChildItem -LiteralPath $interop -File -Filter '*.dll' |
        Where-Object { $_.BaseName -notin @('Assembly-CSharp','PhotonRealtime','Photon3Unity3D') } |
        Sort-Object @{Expression={ $_.BaseName -notin @('BestHTTP','Assembly-CSharp-firstpass') }}, Name
    foreach ($candidate in $others) {
        $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($candidate.FullName)
        try {
            if (!$assembly.MainModule.GetType('BestHTTP.HTTPManager')) { continue }
            if ($assembly.MainModule.AssemblyReferences.Name -cnotcontains 'Il2CppInterop.Runtime') {
                throw 'Expected a generated BestHTTP proxy.'
            }
            & "$PSScriptRoot/Test-InteropBindings.ps1" -Assembly $assembly -Name BestHTTP
            $httpFound = $true
            break
        } finally { $assembly.Dispose() }
    }
    if (!$httpFound) { throw 'Generated Interop lacks BestHTTP.HTTPManager.' }
}
