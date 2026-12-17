[CmdletBinding()]
param([Parameter(Mandatory=$true)][ValidateNotNullOrEmpty()][string]$GamePath, [switch]$InspectRecNet)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $GamePath).FullName
if ($root -match '[;,]') { throw 'MSBuild requires a game path without commas or semicolons.' }
Push-Location -LiteralPath $PSScriptRoot
try {
    $sdk = & dotnet --version
    if ($LASTEXITCODE -ne 0 -or $sdk -ne '6.0.428') { throw 'Install .NET SDK 6.0.428 x64.' }
    foreach ($name in @('core/BepInEx.Core','core/BepInEx.Unity.IL2CPP','core/Il2CppInterop.Runtime','core/0Harmony',
                         'interop/Assembly-CSharp','interop/Il2Cppmscorlib','interop/Il2CppSystem',
                         'interop/UnityEngine.CoreModule','interop/UnityEngine.UnityWebRequestModule','interop/Backtrace.Unity')) {
        $path = Join-Path $root "BepInEx/$name.dll"
        if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $path. Use BepInEx 6 IL2CPP with generated 20230414 interop." }
        $identity = [Reflection.AssemblyName]::GetAssemblyName($path)
        if ($identity.Name -ne ($name -split '/')[-1]) { throw "Unexpected assembly identity in $path" }
        if ($identity.Name -eq 'BepInEx.Core' -and $identity.Version.Major -ne 6) { throw 'Requires BepInEx 6.' }
    }
    if ($InspectRecNet) {
        Add-Type -LiteralPath (Join-Path $root "BepInEx/core/Mono.Cecil.dll")
        & (Join-Path $PSScriptRoot "scripts/Get-RecNetSignatures.ps1") -InteropPath (Join-Path $root "BepInEx/interop") | Tee-Object -FilePath (Join-Path $PSScriptRoot "recnet-signatures.txt")
    }
    & dotnet build ./KromaRec-Patch.csproj -c Release "-p:GamePath=$root" "-t:Rebuild" --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. Check the game version and generated interop.' }
    $dll = Join-Path $PSScriptRoot 'bin/Release/net6.0/KromaRec-Patch.dll'
    $result = [Reflection.AssemblyName]::GetAssemblyName($dll)
    if ($result.Name -ne 'KromaRec-Patch' -or $result.Version.ToString(3) -ne '0.7.2') { throw 'Unexpected build output.' }
    Get-FileHash -LiteralPath $dll -Algorithm SHA256 | Format-List
} finally {
    Pop-Location
}
