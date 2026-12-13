"""Test argument forwarding and native log classification using a disposable curl fixture."""
import os
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory() as work:
    game = Path(work)
    cfg = game / 'BepInEx/config/net.kromarec.patch.cfg'
    cfg.parent.mkdir(parents=True)
    cfg.write_bytes((root / 'config' / 'https.cfg').read_bytes())
    log = game / 'BepInEx/LogOutput.log'
    log.write_text('Discovery GET via HTTPS to ns.rec.test:443.\nDiscovery failed before HTTP.\nLegacyTlsAuthentication.NotifyServerCertificate\n')
    curl = game / 'curl.exe'
    curl.write_text("""#!/bin/sh
case "$*" in
  *--version*) echo Schannel ;;
  *--tlsv1.2*--tls-max*1.2*https://ns.rec.test/) printf 200 ;;
  *revocation.test*) echo CRYPT_E_NO_REVOCATION_CHECK; exit 35 ;;
  *) exit 35 ;;
esac
""")
    curl.chmod(0o700)
    cmd = ['pwsh', '-NoProfile', '-File', str(root / 'scripts/Test-DiscoverySchannel.ps1'),
           '-GamePath', work, '-Tls12']
    env = dict(os.environ, PATH=work + os.pathsep + os.environ['PATH'])
    output = subprocess.check_output(cmd, env=env, text=True)
    assert 'SCHANNEL=HTTP_RESPONSE' in output and 'CERTIFICATE_STAGE_OBSERVED' in output, output
    cfg.write_text('[Backend]\nBaseUrl=https://other.test\n')
    output = subprocess.check_output(cmd, env=env, text=True)
    assert 'TLS_HANDSHAKE_FAILED' in output and 'OTHER_ORIGIN' in output
    cfg.write_text('[Backend]\nBaseUrl=https://revocation.test:8080\n')
    assert "REVOCATION_CHECK_UNAVAILABLE" in subprocess.check_output(cmd, env=env, text=True)
    print('PASS | Schannel CLI fixture and native log correlation')
