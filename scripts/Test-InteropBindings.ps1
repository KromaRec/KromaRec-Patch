# Caller reads the managed metadata using the pinned Mono.Cecil library.
[CmdletBinding()]
param([Parameter(Mandatory)]$Assembly, [Parameter(Mandatory)][string]$Name)
$ErrorActionPreference = 'Stop'
$requiredType = switch ($name) {
    'BestHTTP' { 'BestHTTP.HTTPManager' }
    'Assembly-CSharp' { 'HPEENKELKDJ' }
    'PhotonRealtime' { 'GICDPFOMCGN' }
    'Photon3Unity3D' { 'ExitGames.Client.Photon.PhotonPeer' }
}
$type = $assembly.MainModule.GetType($requiredType)
if (!$type) { throw "Incompatible $name.dll. Missing 20230414 type $requiredType." }
if ($name -eq 'BestHTTP') {
    foreach ($entry in @('SendRequest','SendRequestImpl')) {
        $hooks = @($type.Methods | Where-Object {
            $_.Name -ceq $entry -and !$_.IsAbstract -and !$_.HasGenericParameters -and
            $_.Parameters.Count -eq 1 -and $_.Parameters[0].ParameterType.FullName -ceq 'BestHTTP.HTTPRequest'
        })
        if ($hooks.Count -ne 1) { throw "Expected one BestHTTP.HTTPManager.$entry(HTTPRequest) hook." } 
    }
}
if ($name -eq 'Photon3Unity3D' -and !$assembly.MainModule.GetType('ExitGames.Client.Photon.ConnectionProtocol').IsEnum) {
    throw 'Missing Photon ConnectionProtocol enum.'
}
if ($name -eq 'Assembly-CSharp') {
    $factory = @($type.Methods | Where-Object {
        $_.Name -ceq 'MGKINLFMJLB' -and !$_.IsStatic -and !$_.HasParameters -and
        $_.ReturnType.FullName -ceq 'Photon.Realtime.AppSettings'
    })
    if ($factory.Count -ne 1) { throw 'Expected one 20230414 AppSettings instance factory.' }
}
if ($name -eq 'PhotonRealtime') {
    if ($type.BaseType.FullName -cne 'ExitGames.Client.Photon.PhotonPeer' -or
        !$assembly.MainModule.GetType('PPHMFCHPECA').IsEnum -or
        !$assembly.MainModule.GetType('LCBFGLBDFHG').IsClass) {
        throw 'Incompatible Photon peer or authentication types.'
    }
    foreach ($method in @('IGAAMJJJFKB','CADOCIIEJAD')) {
        $tail = if ($method -eq 'IGAAMJJJFKB') { 'System.Boolean' }
                else { 'PPHMFCHPECA,ExitGames.Client.Photon.ConnectionProtocol' }
        $expected = "System.String,System.String,LCBFGLBDFHG,System.String,$tail"
        $bindings = @($type.Methods | Where-Object {
            $_.Name -ceq $method -and !$_.IsStatic -and !$_.IsAbstract -and !$_.HasGenericParameters -and $_.ReturnType.FullName -ceq 'System.Boolean' -and
            ($_.Parameters.ParameterType.FullName -join ',') -ceq $expected
        })
        if ($bindings.Count -ne 1) { throw "Incompatible 20230414 Photon signature for $method." }
    }
}
