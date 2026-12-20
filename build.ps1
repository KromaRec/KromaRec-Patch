[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][ValidateNotNullOrEmpty()][string]$GamePath,
    [switch]$InspectRecNet,
    [string]$ClientPath
)
$ErrorActionPreference = 'Stop'
if ($env:OS -eq 'Windows_NT') {
    $policy = Get-ExecutionPolicy
    if ($policy -eq 'Restricted') { throw 'Scripts are restricted. See README for policy diagnostics.' }
    if ($InspectRecNet) {
        $inspect = Join-Path $PSScriptRoot 'scripts/Get-RecNetSignatures.ps1'
        if (!(Test-Path -LiteralPath $inspect -PathType Leaf)) { throw "Missing $inspect. Extract the complete ZIP." }
        $zone = Get-Content -LiteralPath $inspect -Stream Zone.Identifier -ErrorAction SilentlyContinue
        if ($zone -match 'ZoneId=[34]' -and $policy -eq 'RemoteSigned') {
            throw "Downloaded script marked as remote. Review $inspect and unblock that file only if trusted."
        }
        if ($policy -eq 'AllSigned' -and (Get-AuthenticodeSignature -LiteralPath $inspect).Status -ne 'Valid') {
            throw 'The inspection script requires an approved signature under AllSigned.'
        }
    }
}
if (!(Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue)) {
    throw 'dotnet is missing from PATH. Install .NET SDK 6.0.428 x64 and reopen PowerShell.'
}
Push-Location -LiteralPath $PSScriptRoot
try {
    if (!(& dotnet --list-sdks | Where-Object { $_ -match '^6\.0\.428\s' })) {
        throw 'Missing .NET SDK 6.0.428. Check dotnet --list-sdks and x64 PATH order.'
    }
    $sdk = & dotnet --version
    if ($LASTEXITCODE -ne 0 -or $sdk -ne '6.0.428') { throw 'SDK selection failed. Check global.json and dotnet --info.' }
} finally { Pop-Location }
if (!(Test-Path -LiteralPath $GamePath -PathType Container)) { throw 'GamePath must point to the installed game directory.' }
$root = (Get-Item -LiteralPath $GamePath).FullName
if ($root -match '[;,]') { throw 'MSBuild requires a game path without commas or semicolons.' }
foreach ($name in 'RecRoom.exe','GameAssembly.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $root $name) -PathType Leaf)) {
        throw "Incorrect GamePath or incomplete installation. Missing $name in $root."
    }
}
if (!$ClientPath) { $ClientPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'KromaRecClient' }
if (Test-Path -LiteralPath $ClientPath -PathType Container) {
    Write-Host 'Sibling installer detected. This build uses the patch configuration and leaves the installer unchanged.'
} elseif ($PSBoundParameters.ContainsKey('ClientPath')) { Write-Warning 'Optional ClientPath does not exist. Building standalone.' }
foreach ($name in @('core/BepInEx.Core','core/BepInEx.Unity.IL2CPP','core/Il2CppInterop.Runtime','core/0Harmony',
    'core/Il2CppInterop.HarmonySupport','core/Mono.Cecil','interop/Assembly-CSharp','interop/RecNet.Runtime',
    'interop/Il2Cppmscorlib','interop/Il2CppSystem','interop/UnityEngine.CoreModule',
    'interop/UnityEngine.UnityWebRequestModule','interop/Backtrace.Unity')) {
    $path = Join-Path $root "BepInEx/$name.dll"
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
        if ($name.StartsWith('core/')) { throw "Missing loader dependency $path. Check BepInEx 6 IL2CPP x64." }
        throw "Missing generated proxy $path. Use the genuine Interop set produced by this 20230414 installation."
    }
    try { $identity = [Reflection.AssemblyName]::GetAssemblyName($path) }
    catch { throw "Unreadable assembly $path. Check file integrity, permissions and locks." }
    if ($identity.Name -ne ($name -split '/')[-1]) { throw "Unexpected assembly identity in $path" }
    if ($identity.Name -eq 'BepInEx.Core' -and $identity.Version.Major -ne 6) { throw 'Requires BepInEx 6.' }
}
Add-Type -LiteralPath (Join-Path $root 'BepInEx/core/Mono.Cecil.dll')
$runtime = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $root 'BepInEx/interop/RecNet.Runtime.dll'))
try {
    $refs = $runtime.MainModule.AssemblyReferences | ForEach-Object { $_.Name }
    if (!($runtime.MainModule.GetType('CDMLNBEJKKH')) -or !($refs -contains 'Il2CppInterop.Runtime')) {
        throw 'RecNet.Runtime does not match the expected 20230414 generated proxy structure. Do not install test assemblies.'
    }
} finally { $runtime.Dispose() }
if ($InspectRecNet) {
    & (Join-Path $PSScriptRoot 'scripts/Get-RecNetSignatures.ps1') -InteropPath (Join-Path $root 'BepInEx/interop') |
        Tee-Object -FilePath (Join-Path $PSScriptRoot 'recnet-signatures.txt')
}
Push-Location -LiteralPath $PSScriptRoot
try {
    $dll = Join-Path $PSScriptRoot 'bin/Release/net6.0/KromaRec-Patch.dll'
    foreach ($dir in 'bin/Release/net6.0','obj/Release/net6.0') {
        $folder = Join-Path $PSScriptRoot $dir
        if (Test-Path -LiteralPath $folder) {
            foreach ($item in (Get-ChildItem -LiteralPath $folder -File -Recurse -Filter 'KromaRec-Patch.*')) {
                try { $stream = [IO.File]::Open($item.FullName,'Open','ReadWrite','None'); $stream.Dispose() }
                catch { throw "Locked or unwritable build artifact $($item.FullName). Close the game or process using it." }
            }
        }
    }
    & dotnet build ./KromaRec-Patch.csproj -c Release "-p:GamePath=$root" "-t:Rebuild" --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. Check the first compiler error, matching Interop, dependencies and output file locks.' }
    $result = [Reflection.AssemblyName]::GetAssemblyName($dll)
    if ($result.Name -ne 'KromaRec-Patch' -or $result.Version.ToString(3) -ne '0.7.5') { throw 'Unexpected build output.' }
    Get-FileHash -LiteralPath $dll -Algorithm SHA256 | Format-List
} finally { Pop-Location }
