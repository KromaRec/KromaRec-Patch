[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GamePath,
    [string]$ManifestPath,
    [string]$ClientPath
)
$ErrorActionPreference = 'Stop'
function Run-DotNet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed ($LASTEXITCODE). See diagnostics above." }
}
Push-Location -LiteralPath $PSScriptRoot
try {
    $GamePath = (Resolve-Path -LiteralPath $GamePath).Path
    if ($ManifestPath) { $ManifestPath = (Resolve-Path -LiteralPath $ManifestPath).Path }
    $relativeConfig = 'config/net.kromarec.patch.cfg'
    $patchConfig = Join-Path $PSScriptRoot $relativeConfig
    $clientRoots = if ($PSBoundParameters.ContainsKey('ClientPath')) {
        $ClientPath
    } else {
        Join-Path (Split-Path -Parent $PSScriptRoot) 'KromaRecClient'
        Join-Path $PSScriptRoot 'KromaRecClient'
    }
    $clientConfig = foreach ($root in $clientRoots) {
        $candidate = Join-Path $root $relativeConfig
        if (Test-Path -LiteralPath $candidate -PathType Leaf) {
            (Resolve-Path -LiteralPath $candidate).Path
            break
        }
    }
    if (!(Test-Path -LiteralPath $patchConfig -PathType Leaf)) { throw "Missing patch configuration: $patchConfig" }
    if (!$clientConfig) { throw "Missing client $relativeConfig. Specify the KromaRecClient directory with -ClientPath." }
    Write-Host "Client config: $clientConfig"
    $configs = @($patchConfig, $clientConfig)
    foreach ($name in @('local-http.cfg','local-tls-services.cfg','https.cfg','https-8080.cfg')) {
        $profile = Join-Path $PSScriptRoot "config/$name"
        if (!(Test-Path -LiteralPath $profile -PathType Leaf)) { throw "Missing $name in config. Extract the complete archive." }
        $configs += $profile
    }
    if (![Environment]::Is64BitProcess) { throw 'Use an x64 PowerShell process and x64 SDK.' }
    if (!(Get-Command dotnet -ErrorAction SilentlyContinue) -or
        !(& dotnet --list-sdks | Where-Object { $_ -match '^6\.0\.428 ' }) -or
        (& dotnet --version) -ne '6.0.428') { throw 'Install .NET SDK 6.0.428 x64. Run from the extracted source tree.' }
    if (!(Test-Path -LiteralPath $GamePath -PathType Container)) { throw 'GamePath must be the game directory.' }
    $game = (Get-Item -LiteralPath $GamePath).FullName
    if ($ManifestPath) {
        $identity = & "$PSScriptRoot/scripts/Test-DepotIdentity.ps1" -GamePath $game -ManifestPath $ManifestPath
        if ($identity -ne 'DEPOT_CORE_FILES_MATCH') { throw "Optional depot fingerprint check failed ($identity)." }
        Write-Host 'Four core files match the supplied depot record.'
    }
    & "$PSScriptRoot/scripts/Test-LocalGame.ps1" -GamePath $game -RequireInterop
    $core = Join-Path $game 'BepInEx/core'
    $report = Join-Path $PSScriptRoot 'obj/RecNet-signatures.txt'
    New-Item -ItemType Directory -Force -Path (Split-Path $report) | Out-Null
    & "$PSScriptRoot/scripts/Get-RecNetSignatures.ps1" -InteropPath (Join-Path $game 'BepInEx/interop') |
        Set-Content -Encoding UTF8 -LiteralPath $report
    Write-Host "Local RecNet wrapper signatures: $report"
    Write-Host 'Local compatibility checks passed. Running managed checks and fixture compilation.'
    Run-DotNet run --project tests/ProtocolChecks.csproj -c Release
    & "$PSScriptRoot/tests/Bindings.ps1" -LoaderPath $core
    Run-DotNet build tests/LoaderApi/LoaderApi.csproj -c Release "-p:LoaderPath=$core"
    foreach ($cfg in $configs) {
        Run-DotNet run --project tests/BepInExConfig -c Release "-p:LoaderPath=$core" '--' $cfg
    }
    Write-Host 'Building production DLL from local game Interop.'
    Run-DotNet build KromaRec-Patch.csproj -c Release "-t:Rebuild" "-p:GamePath=$game" "-p:LoaderPath=$core"
    $dll = Get-Item -LiteralPath "$PSScriptRoot/bin/Release/net6.0/KromaRec.Patch.dll"
    $identity = [Reflection.AssemblyName]::GetAssemblyName($dll.FullName)
    if ($identity.Name -cne 'KromaRec.Patch' -or $identity.Version.ToString() -ne '0.6.0.0') {
        throw 'The production build emitted an unexpected assembly identity.'
    }
    Write-Host "DLL $($dll.FullName)"
    Write-Host "SHA-256 $((Get-FileHash -LiteralPath $dll.FullName).Hash)"
} finally { Pop-Location }
