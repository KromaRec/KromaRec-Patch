[CmdletBinding(SupportsShouldProcess=$true)]
param(
    [Parameter(Mandatory)][string]$GamePath,
    [switch]$DebugDiscovery
)
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $GamePath).FullName
if (Get-Process -Name RecRoom -ErrorAction SilentlyContinue) { throw 'Close Rec Room before installing.' }
foreach ($file in 'GameAssembly.dll','RecRoom.exe') {
    if ((Get-Item -LiteralPath (Join-Path $root $file)).Length -eq 0) { throw "Empty game file $file." }
}
$plugins = Join-Path $root 'BepInEx/plugins'
$settings = Join-Path $root 'BepInEx/config'
$dll = Join-Path $plugins 'KromaRec-Patch.dll'
$cfg = Join-Path $settings 'net.kromarec.patch.cfg'
if (Test-Path -LiteralPath $plugins) {
    $duplicate = Get-ChildItem -LiteralPath $plugins -File -Recurse -Filter 'KromaRec-Patch.dll' |
        Where-Object { $_.FullName -ne [IO.Path]::GetFullPath($dll) }
    if ($duplicate) { throw 'Another KromaRec-Patch.dll is present in a plugin subdirectory.' }
}
$existing = Test-Path -LiteralPath $cfg -PathType Leaf
$source = if ($existing) { $cfg } else { Join-Path $PSScriptRoot 'config/net.kromarec.patch.cfg' }
$content = [IO.File]::ReadAllText($source)
if ($DebugDiscovery) {
    $pattern = [regex]'(?im)^([ \t]*Debug[ \t]*=[ \t]*)(?:false|true)([ \t]*)(?=\r?$)'
    if ($pattern.Matches($content).Count -ne 1) { throw 'Expected one Debug setting. Review the installed config.' }
    $content = $pattern.Replace($content, '${1}true${2}')
}
if (!$PSCmdlet.ShouldProcess($root,'Build, back up and install KromaRec-Patch 0.7.6')) { return }
# Always use this installation's own proxies. Ignore any previous build output.
& (Join-Path $PSScriptRoot 'build.ps1') -GamePath $root -InspectRecNet
$built = Join-Path $PSScriptRoot 'bin/Release/net6.0/KromaRec-Patch.dll'
if ([Reflection.AssemblyName]::GetAssemblyName($built).Version.ToString(3) -ne '0.7.6') { throw 'Unexpected version.' }
$backup = Join-Path $HOME ('KR-backup-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $backup | Out-Null
New-Item -ItemType Directory -Force -Path $plugins,$settings | Out-Null
foreach ($item in $dll,$cfg) {
    if (Test-Path -LiteralPath $item) { Copy-Item -LiteralPath $item -Destination $backup }
}
Write-Output "Backup $backup"
$hadDll = Test-Path -LiteralPath $dll
try {
    Copy-Item -LiteralPath $built -Destination $dll -Force
    if ((Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath $built).Hash) { throw 'DLL copy mismatch.' }
    if (!$existing -or $DebugDiscovery) {
        [IO.File]::WriteAllText($cfg,$content,[Text.UTF8Encoding]::new($false))
    }
} catch {
    if ($hadDll) { Copy-Item -LiteralPath (Join-Path $backup 'KromaRec-Patch.dll') -Destination $dll -Force }
    elseif (Test-Path -LiteralPath $dll) { Remove-Item -LiteralPath $dll }
    if ($existing -and $DebugDiscovery) { Copy-Item -LiteralPath (Join-Path $backup 'net.kromarec.patch.cfg') -Destination $cfg -Force }
    elseif (!$existing -and (Test-Path -LiteralPath $cfg)) { Remove-Item -LiteralPath $cfg }
    throw
}
Write-Output "Installed 0.7.6. Review $cfg before launch."
