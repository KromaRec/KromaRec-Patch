# Exercise the isolated signature checker using managed test types.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$LoaderPath)
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $LoaderPath 'Mono.Cecil.dll')
$checker = Join-Path $PSScriptRoot '../scripts/Test-InteropBindings.ps1'
$file = Join-Path $PSScriptRoot 'bin/Release/net6.0/ProtocolChecks.dll'
$assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file)
try {
    foreach ($name in @('Assembly-CSharp','PhotonRealtime','Photon3Unity3D')) {
        & $checker -Assembly $assembly -Name $name
    }
    $peer = $assembly.MainModule.GetType('GICDPFOMCGN')
    $method = $peer.Methods | Where-Object { $_.Name -eq 'IGAAMJJJFKB' }
    $method.IsStatic = $true
    try {
        & $checker -Assembly $assembly -Name PhotonRealtime
        throw 'Invalid static binding accepted.'
    } catch {
        if ($_.Exception.Message -notlike 'Incompatible 20230414 Photon signature*') { throw }
    }
    Write-Output 'PASS | fixture signatures accepted and invalid static binding rejected'
} finally { $assembly.Dispose() }
