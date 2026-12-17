[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256)
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Run this read-only check on the Windows game PC.' }
$hash = [Security.Cryptography.SHA256]::Create()
$found = $false
try {
    foreach ($store in 'Cert:\CurrentUser\Root','Cert:\LocalMachine\Root') {
        foreach ($cert in (Get-ChildItem -LiteralPath $store)) {
            $actual = [BitConverter]::ToString($hash.ComputeHash($cert.RawData)).Replace('-','')
            if ($actual -eq $Sha256) {
                $found = $true
                $now = Get-Date
                $valid = $now -ge $cert.NotBefore -and $now -le $cert.NotAfter
                Write-Output "Matching root visible in $store. Within validity period=$valid"
                if (!$valid) { throw 'Root outside its validity period.' }
            }
        }
    }
} finally { $hash.Dispose() }
if (!$found) { throw 'Expected SHA-256 root is absent. No changes were made.' }
