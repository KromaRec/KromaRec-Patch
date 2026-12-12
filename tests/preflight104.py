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
assert subprocess.check_output([binary, "--version"], text=True).strip() in ("KromaRec 0.10.4", "KromaRec 0.10.5", "KromaRec 0.10.6", "KromaRec 0.10.7", "KromaRec 0.10.8")
with tempfile.TemporaryDirectory() as tmp:
    cert = Path(tmp) / "cert.pem"
    key = Path(tmp) / "key.pem"
    subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-days", "1",
                    "-subj", "/CN=KromaRec test CA", "-addext", "basicConstraints=critical,CA:TRUE",
                    "-keyout", key, "-out", cert], check=True, stderr=subprocess.DEVNULL)
    # Issue a distinct leaf so the positive path exercises an actual private CA.
    root = cert
    cert = Path(tmp) / "leaf.pem"
    leaf_key = Path(tmp) / "leaf.key"
    csr = Path(tmp) / "leaf.csr"
    extensions = Path(tmp) / "leaf.ext"
    extensions.write_text("basicConstraints=CA:FALSE\nsubjectAltName=DNS:*.rec.test\nextendedKeyUsage=serverAuth\n")
    subprocess.run(["openssl", "req", "-new", "-newkey", "rsa:2048", "-nodes", "-subj",
                    "/CN=Test leaf", "-keyout", leaf_key, "-out", csr], check=True, stderr=subprocess.DEVNULL)
    subprocess.run(["openssl", "x509", "-req", "-in", csr, "-CA", root, "-CAkey", key,
                    "-CAcreateserial", "-out", cert, "-days", "1", "-extfile", extensions], check=True)
    key = leaf_key
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    env = {k:v for k,v in os.environ.items() if not k.startswith("KROMAREC_")}
    env.update(KROMAREC_BIND=f"127.0.0.1:{port}", KROMAREC_DOMAIN="rec.test",
               KROMAREC_DB=str(Path(tmp) / "test.db"), KROMAREC_JWT_SECRET=secrets.token_hex(32))
    if subprocess.check_output([binary, "--version"], text=True).strip() == "KromaRec 0.10.8":
        env["KROMAREC_NETWORK_MODE"] = "https-proxy"
    backend = subprocess.Popen([binary], cwd=binary.parent.parent, env=env, stderr=subprocess.PIPE)
    try:
        assert b"KromaRec listening" in backend.stderr.readline()
        class Proxy(BaseHTTPRequestHandler):
            def log_message(self, *args):
                pass

            def do_GET(self):
                if self.headers["Host"] in ("denied.rec.test", "error.rec.test"):
                    self.send_response(401 if self.headers["Host"] == "denied.rec.test" else 503)
                    self.end_headers()
                    self.wfile.write(b"secret-marker")
                    return
                upstream = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
                try:
                    upstream.request(self.command, self.path, headers={"Host": self.headers["Host"], "X-Forwarded-Proto": "https"})
                    res = upstream.getresponse()
                    self.send_response(res.status)
                    self.send_header("Content-Type", res.getheader("Content-Type", "application/octet-stream"))
                    self.end_headers()
                    body = res.read()
                    if self.headers["Host"] == "ns.rec.test" and self.path == "/" and env.get("KROMAREC_NETWORK_MODE") == "https-proxy":
                        import json
                        assert json.loads(body) == json.loads((Path(__file__).resolve().parents[1] / "config/local-tls-services.json").read_text())
                    self.wfile.write(body)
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
                if host == "unknown.test":
                    raise socket.gaierror("secret-marker")
                if host == "refused.test":
                    raise ConnectionRefusedError("secret-marker")
                if host.endswith(".rec.test") or host == "wrong.test":
                    return original("127.0.0.1", proxy.server_port, *args, **kwargs)
                return original(host, target, *args, **kwargs)
            try:
                with patch.object(socket, "getaddrinfo", resolve):
                    try:
                        verify("https://ns.rec.test", "https://match.rec.test")
                    except ValueError as exc:
                        assert "TLS certificate trust chain failed" in str(exc)
                    else:
                        raise AssertionError("untrusted certificate accepted")
                    try:
                        verify("https://wrong.test", ca=str(root))
                    except ValueError as exc:
                        assert "TLS hostname mismatch" in str(exc)
                    else:
                        raise AssertionError("certificate for the wrong host accepted")
                    for host, reason in [("unknown.test", "DNS resolution failed"),
                                         ("refused.test", "TCP connection refused"),
                                         ("denied.rec.test", "authentication required (HTTP 401)"),
                                         ("error.rec.test", "HTTP error (HTTP 503)")]:
                        try:
                            verify("https://" + host, ca=str(root))
                        except ValueError as exc:
                            assert reason in str(exc) and "secret-marker" not in str(exc), str(exc)
                        else:
                            raise AssertionError("failure was accepted")
                    if env.get("KROMAREC_NETWORK_MODE") == "https-proxy":
                        for verb, path in [("POST", "/api/gamesight/event"), ("GET", "/api/gameconfigs/v1/all"), ("GET", "/api/config/v1/amplitude")]:
                            conn = http.client.HTTPSConnection("api.rec.test", context=ssl.create_default_context(cafile=str(root)), timeout=5)
                            try:
                                conn.request(verb, path)
                                resp = conn.getresponse()
                                assert resp.status == 200
                                resp.read()
                            finally:
                                conn.close()
                        conn = http.client.HTTPSConnection("ns.rec.test", context=ssl.create_default_context(cafile=str(root)), timeout=5)
                        try:
                            conn.request("GET", "/")
                            res = conn.getresponse()
                            assert res.status == 200
                            import json
                            directory = json.loads(res.read())
                            assert len(directory) == 33
                        finally:
                            conn.close()
                        subprocess.run(["dotnet", "run", "--project", "tests/ProtocolChecks.csproj", "-c", "Release", "--", "--tls-directory-stdin"],
                            cwd=Path(__file__).resolve().parents[1], input=json.dumps(directory) + "\n", text=True, check=True, timeout=90)
                        print("PASS | TLS startup routes, strict upstream scheme and managed consumption of live directory")
                    verify("https://ns.rec.test", ca=str(root))
                    verify("https://ns.rec.test", "https://match.rec.test", str(root), tls12=True, all_services=True)
                    try:
                        verify("https://ns.rec.test", "https://match.rec.test:8443", str(root))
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
