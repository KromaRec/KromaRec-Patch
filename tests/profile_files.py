"""Release gate for the actual extracted profile files. No game needed."""
from configparser import ConfigParser
from pathlib import Path
root = Path(__file__).resolve().parents[1]
required = ['net.kromarec.patch.cfg', 'local-http.cfg', 'https.cfg', 'local-tls-services.cfg', 'https-8080.cfg']
paths = [root/'config'/f for f in required] + [root/'KromaRecClient/config/net.kromarec.patch.cfg']
for path in paths:
    cfg = ConfigParser(interpolation=None, strict=True)
    with path.open(encoding='utf-8-sig') as source:
        cfg.read_file(source)
    assert set(cfg.sections()) == {'Backend', 'Analytics', 'Photon', 'General'}
    assert set(cfg['Backend']) == {'baseurl','matchurl'}
    assert cfg['Photon']['region'] == 'eu' and cfg['Photon']['nameserverhost'] == '192.168.1.219'
    assert cfg['Photon']['nameserverport'] == '5058'
    assert cfg['Photon']['realtimeappid'] == '7a6eafd9-8a49-47bd-98da-c743525a3e72'
    assert cfg['Analytics'].getboolean('disabletelemetry')
    assert cfg['General'].getboolean('enabled')
assert paths[0].read_bytes() == paths[1].read_bytes() == paths[-1].read_bytes()
assert all(path.name in (root/'build.ps1').read_text() for path in paths)
assert '"-t:Rebuild"' in (root/'build.ps1').read_text()
print("PASS | six distinct paths, unique keys, EU defaults and build coverage")
