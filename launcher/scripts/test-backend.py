"""Run launcher integration against a disposable, loopback-only KromaRec backend."""
import argparse
from contextlib import ExitStack
import http.client
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
import secrets
import socket
import ssl
import subprocess
import tempfile
import threading
import time
from urllib.parse import urlencode


def free_port():
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        return sock.getsockname()[1]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("backend", type=Path, help="directory containing bin/kromarec and assets")
    backend = parser.parse_args().backend.resolve()
    with tempfile.TemporaryDirectory() as temp, ExitStack() as stack:
        root = Path(temp)
        cert, key = root / "test.pem", root / "key.pem"
        subprocess.run(["openssl", "req", "-x509", "-nodes", "-newkey", "rsa:2048",
                        "-subj", "/CN=localhost", "-addext", "subjectAltName=IP:127.0.0.1",
                        "-days", "1", "-out", cert, "-keyout", key], stderr=subprocess.DEVNULL, check=True)
        port = free_port()
        env = dict({k: v for k, v in os.environ.items() if not k.startswith("KROMAREC_")}, KROMAREC_BIND=f"127.0.0.1:{port}", KROMAREC_DOMAIN="rec.test",
                   KROMAREC_DB=str(root / "test.db"), KROMAREC_ASSETS=str(backend / "assets"),
                   KROMAREC_JWT_SECRET=secrets.token_hex(32), KROMAREC_PASSWORD_SIGNUP="true",
                   KROMAREC_PHOTON_REALTIME_APP_ID="7a6eafd9-8a49-47bd-98da-c743525a3e72",
                   KROMAREC_PHOTON_GATE_KEY=secrets.token_hex(32),
                   KROMAREC_PHOTON_GATE_ADDR=f"127.0.0.1:{free_port()}")
        daemon = subprocess.Popen([backend / "bin/kromarec"], env=env, cwd=root, stdout=subprocess.DEVNULL)
        def stop():
            daemon.terminate()
            daemon.wait(timeout=10)
        stack.callback(stop)

        def request(host, verb, path, body=b"", headers=None):
            h = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
            try:
                h.request(verb, path, body, dict(headers or {}, Host=host + ".rec.test"))
                r = h.getresponse()
                return r.status, r.getheader("Content-Type", "application/octet-stream"), r.read()
            finally:
                h.close()

        for _ in range(100):
            if daemon.poll() is not None:
                raise RuntimeError("Backend exited before startup")
            try:
                if request("ns", "GET", "/")[0] == 200:
                    break
            except OSError:
                time.sleep(.05)
        else:
            raise RuntimeError("Backend did not start")

        routes = {}
        context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        context.load_cert_chain(cert, key)

        class Bridge(BaseHTTPRequestHandler):
            def log_message(self, *_):
                pass

            def forward(self):
                host = self.server.service
                data = self.rfile.read(int(self.headers.get("Content-Length", 0)))
                headers = {k: self.headers[k] for k in ("Authorization", "Content-Type") if k in self.headers}
                status, mime, body = request(host, self.command, self.path, data, headers)
                if host == "ns" and status == 200 and self.path == "/":
                    body = json.dumps({k: routes.get(v, v) for k, v in json.loads(body).items()}).encode()
                self.send_response(status)
                self.send_header("Content-Type", mime)
                self.send_header("Content-Length", str(len(body)))
                self.end_headers()
                self.wfile.write(body)

            do_GET = do_POST = forward

        for host in ("ns", "auth", "accounts", "api", "match"):
            bridge = ThreadingHTTPServer(("127.0.0.1", 0), Bridge)
            bridge.service = host
            bridge.socket = context.wrap_socket(bridge.socket, server_side=True)
            threading.Thread(target=bridge.serve_forever, daemon=True).start()
            stack.callback(bridge.server_close)
            stack.callback(bridge.shutdown)
            routes[f"https://{host}.rec.test"] = f"https://127.0.0.1:{bridge.server_port}"
        password = secrets.token_urlsafe(24)
        status, _, body = request("auth", "POST", "/connect/token",
                                  urlencode(dict(grant_type="create_account", password=password)).encode(),
                                  {"Content-Type": "application/x-www-form-urlencoded"})
        assert status == 200, "Disposable signup failed"
        token = json.loads(body)["access_token"]
        status, _, body = request("accounts", "GET", "/account/me", headers={"Authorization": "Bearer " + token})
        assert status == 200, "Disposable profile failed"
        env.update(KR_TEST_NS=routes["https://ns.rec.test"], KR_TEST_PASSWORD=password,
                   KR_TEST_USERNAME=json.loads(body)["username"], SSL_CERT_FILE=str(cert),
                   NO_PROXY="*", no_proxy="*")
        subprocess.run(["cargo", "test", "--locked", "live_discovery_and_profile", "--", "--ignored"],
                       env=env, cwd=Path(__file__).resolve().parents[1], check=True)


if __name__ == "__main__":
    main()
