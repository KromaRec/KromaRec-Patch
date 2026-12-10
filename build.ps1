[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GamePath,
    [string]$ManifestPath = $env:KROMAREC_DEPOT_MANIFEST
)
$ErrorActionPreference = 'Stop'
function Run-DotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed ($LASTEXITCODE). See diagnostics above." }
}
$GamePath = (Resolve-Path -LiteralPath $GamePath).Path
if ($ManifestPath) { $ManifestPath = (Resolve-Path -LiteralPath $ManifestPath).Path }
Push-Location -LiteralPath $PSScriptRoot
try {
    if (!(Get-Command dotnet -ErrorAction SilentlyContinue) -or
        !(& dotnet --list-sdks | Where-Object { $_ -match '^6\.0\.428 ' }) -or
        (& dotnet --version) -ne '6.0.428') { throw 'Install .NET SDK 6.0.428 x64. Run from the extracted source tree.' }
    if (!(Test-Path -LiteralPath $GamePath -PathType Container)) { throw 'GamePath must be the game directory.' }
    $game = (Get-Item -LiteralPath $GamePath).FullName
    $record = 'manifest_471711_6426603215211043630.txt'
    if (!$ManifestPath) {
        foreach ($folder in @($game, (Join-Path $game 'manifest'), $PSScriptRoot, (Join-Path (Split-Path $game) 'manifest'))) {
            $candidate = Join-Path $folder $record
            if (Test-Path -LiteralPath $candidate -PathType Leaf) { $ManifestPath = $candidate; break }
        }
    }
    if (!$ManifestPath) { throw "Supply trusted $record via -ManifestPath or KROMAREC_DEPOT_MANIFEST." }
    $identity = & "$PSScriptRoot/scripts/Test-DepotIdentity.ps1" -GamePath $game -ManifestPath $ManifestPath
    if ($identity -ne 'DEPOT_CORE_FILES_MATCH') { throw "20230414 depot verification failed ($identity)." }
    $core = Join-Path $game 'BepInEx/core'
    $hashes = Get-Content -Raw -LiteralPath "$PSScriptRoot/scripts/loader-core-sha256.json" | ConvertFrom-Json
    foreach ($item in $hashes.PSObject.Properties) {
        $file = Join-Path $core $item.Name
        if (!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-FileHash -LiteralPath $file).Hash -ne $item.Value) {
            throw "Missing or mismatched BepInEx pre.2 dependency $($item.Name)."
        }
    }
    Write-Host 'Verified local 20230414 files and BepInEx pre.2. Checking generated Interop.'
    Add-Type -Path (Join-Path $core 'Mono.Cecil.dll')
    foreach ($name in @('Assembly-CSharp','PhotonRealtime','Photon3Unity3D')) {
        $file = Join-Path $game "BepInEx/interop/$name.dll"
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing Interop $name.dll. Generate wrappers on the verified game first." }
        $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file)
        try {
            if ($assembly.Name.Name -cne $name -or $assembly.MainModule.AssemblyReferences.Name -cnotcontains 'Il2CppInterop.Runtime') {
                throw "Invalid generated Interop proxy $name.dll."
            }
            & "$PSScriptRoot/scripts/Test-InteropBindings.ps1" -Assembly $assembly -Name $name
        } finally { $assembly.Dispose() }
    }
    Write-Host 'Depot and loader verified. Running managed checks and fixture compilation.'
    Run-DotNet run --project tests/ProtocolChecks.csproj -c Release
    & "$PSScriptRoot/tests/Bindings.ps1" -LoaderPath $core
    Run-DotNet build tests/LoaderApi/LoaderApi.csproj -c Release "-p:LoaderPath=$core"
    foreach ($cfg in @('config/net.kromarec.patch.cfg','KromaRecClient/config/net.kromarec.patch.cfg')) {
        Run-DotNet run --project tests/BepInExConfig -c Release "-p:LoaderPath=$core" '--' $cfg
    }
    Write-Host 'Building production DLL from local game Interop.'
    Run-DotNet build KromaRec-Patch.csproj -c Release -t:Rebuild "-p:GamePath=$game" "-p:LoaderPath=$core"
    $dll = Get-Item -LiteralPath "$PSScriptRoot/bin/Release/net6.0/KromaRec.Patch.dll"
    $identity = [Reflection.AssemblyName]::GetAssemblyName($dll.FullName)
    if ($identity.Name -cne 'KromaRec.Patch' -or $identity.Version.ToString() -ne '0.5.2.0') {
        throw 'The production build emitted an unexpected assembly identity.'
    }
    Write-Host "DLL $($dll.FullName)"
    Write-Host "SHA-256 $((Get-FileHash -LiteralPath $dll.FullName).Hash)"
} finally { Pop-Location }
