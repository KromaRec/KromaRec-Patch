"""Exercise the client preflight against a disposable backend behind a local TLS proxy."""
import http.client
import os
from pathlib import Path
import secrets
import socket
import ssl
import subprocess
import sys
import tempfile
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
from https_preflight import verify

binary = Path(sys.argv[1]).resolve()
assert subprocess.check_output([binary, "--version"], text=True).strip() in ("KromaRec 0.10.4", "KromaRec 0.10.5")
with tempfile.TemporaryDirectory() as tmp:
    cert = Path(tmp) / "cert.pem"
    key = Path(tmp) / "key.pem"
    subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-days", "1",
                    "-subj", "/CN=*.rec.test", "-addext", "subjectAltName=DNS:*.rec.test",
                    "-keyout", key, "-out", cert], check=True, stderr=subprocess.DEVNULL)
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    env = {k:v for k,v in os.environ.items() if not k.startswith("KROMAREC_")}
    env.update(KROMAREC_BIND=f"127.0.0.1:{port}", KROMAREC_DOMAIN="rec.test",
               KROMAREC_DB=str(Path(tmp) / "test.db"), KROMAREC_JWT_SECRET=secrets.token_hex(32))
    backend = subprocess.Popen([binary], cwd=binary.parent.parent, env=env, stderr=subprocess.PIPE)
    try:
        assert b"KromaRec listening" in backend.stderr.readline()
        class Proxy(BaseHTTPRequestHandler):
            def log_message(self, *args):
                pass

            def do_GET(self):
                upstream = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
                try:
                    upstream.request(self.command, self.path, headers={"Host": self.headers["Host"]})
                    res = upstream.getresponse()
                    self.send_response(res.status)
                    self.send_header("Content-Type", res.getheader("Content-Type", "application/octet-stream"))
                    self.end_headers()
                    self.wfile.write(res.read())
                finally:
                    upstream.close()

            do_POST = do_GET

        with ThreadingHTTPServer(("127.0.0.1", 0), Proxy) as proxy:
            ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
            ctx.load_cert_chain(cert, key)
            proxy.socket = ctx.wrap_socket(proxy.socket, server_side=True)
            thread = threading.Thread(target=proxy.serve_forever)
            thread.start()
            original = socket.getaddrinfo
            def resolve(host, target, *args, **kwargs):
                if host.endswith(".rec.test") or host == "wrong.test":
                    return original("127.0.0.1", proxy.server_port, *args, **kwargs)
                return original(host, target, *args, **kwargs)
            try:
                with patch.object(socket, "getaddrinfo", resolve):
                    try:
                        verify("https://ns.rec.test", "https://match.rec.test")
                    except ValueError as exc:
                        assert "TLS certificate verification failed" in str(exc)
                    else:
                        raise AssertionError("untrusted certificate accepted")
                    try:
                        verify("https://wrong.test", ca=str(cert))
                    except ValueError as exc:
                        assert "TLS certificate verification failed" in str(exc)
                    else:
                        raise AssertionError("certificate for the wrong host accepted")
                    verify("https://ns.rec.test", ca=str(cert))
                    verify("https://ns.rec.test", "https://match.rec.test", str(cert))
                    try:
                        verify("https://ns.rec.test", "https://match.rec.test:8443", str(cert))
                    except ValueError as exc:
                        assert "Matchmaking differs" in str(exc)
                    else:
                        raise AssertionError("conflicting MatchUrl accepted")
            finally:
                proxy.shutdown()
                thread.join()
    finally:
        backend.terminate()
        backend.wait(timeout=5)
