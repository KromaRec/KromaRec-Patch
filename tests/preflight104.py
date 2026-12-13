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
from https_preflight import verify, prepare_profile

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
    paired = sys.argv[2:] == ["--same-port"]
    if paired:
        assert env.get("KROMAREC_NETWORK_MODE") == "https-proxy"
        env["KROMAREC_HTTPS_PORT"] = "8080"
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
                    upstream.request(self.command, self.path, headers={"Host": self.headers["Host"].split(":")[0], "X-Forwarded-Proto": "https"})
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

        with ThreadingHTTPServer(("127.0.0.1", 8080 if paired else 0), Proxy) as proxy:
            ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
            # Certificate-only probes close immediately after the handshake. Avoid
            # post-handshake ticket writes to their already closed test sockets.
            ctx.num_tickets = 0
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
                    if paired:
                        import json
                        from urllib.parse import urlsplit
                        context = ssl.create_default_context(cafile=str(root))
                        def fetch(method, url):
                            target = urlsplit(url)
                            assert target.scheme == "https" and target.port == 8080
                            assert target.hostname in ("ns.rec.test", "api.rec.test")
                            connection = http.client.HTTPSConnection(target.hostname, target.port, context=context, timeout=5)
                            try:
                                connection.request(method, target.path)
                                response = connection.getresponse()
                                assert response.status == 200, response.status
                                return response.read()
                            finally:
                                connection.close()
                        directory = fetch("GET", "https://ns.rec.test:8080/")
                        project = Path(__file__).resolve().parents[1]
                        local = json.loads((project / "config/local-services.json").read_text())
                        assert json.loads(directory) == {k: v.replace("http://", "https://") for k,v in local.items()}
                        result = subprocess.run(["dotnet", "run", "--project", "tests/ProtocolChecks.csproj", "-c", "Release", "--", "--same-port-stdin"],
                            cwd=project, input=directory, stdout=subprocess.PIPE, check=True, timeout=90)
                        routes = [line.split()[1:] for line in result.stdout.decode().splitlines() if line.startswith("ROUTE ")]
                        assert [m for m,u in routes] == ["POST", "GET", "GET"]
                        for method, url in routes:
                            body = fetch(method, url)
                            if method == "GET": assert json.loads(body) is not None
                            else: assert not body
                            print("PASS |", method, url, 200)
                        print("PASS | 33 matched origins, real TLS on loopback 8080, managed BestHTTP adapter")
                        sys.exit(0)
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
                    output = Path(tmp)/"candidate.cfg"
                    try:
                        prepare_profile(output, "https://ns.rec.test", "192.168.1.219")
                    except ValueError as exc:
                        assert "trust chain failed" in str(exc) and not output.exists()
                    else:
                        raise AssertionError("untrusted configuration exported")
                    # The disposable issuer is trusted in this process only.
                    with patch.dict(os.environ, {"SSL_CERT_FILE":str(root)}):
                        prepare_profile(output, "https://ns.rec.test", "192.168.1.219")
                    cfg = output.read_text()
                    try:
                        prepare_profile(output, "https://ns.rec.test", "192.168.1.219")
                    except ValueError as exc:
                        assert "output exists" in str(exc) and output.read_text() == cfg
                    else:
                        raise AssertionError("existing configuration overwritten")
                    assert cfg.count("MatchUrl = https://match.rec.test") == 1
                    assert "NameServerHost = 192.168.1.219" in cfg and "Region = eu" in cfg and "Debug = false" in cfg
                    print("PASS | HTTPS export and rejection of untrusted issuer")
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
