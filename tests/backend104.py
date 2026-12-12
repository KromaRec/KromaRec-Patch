"""Run the managed consumer against an extracted, disposable Linux backend."""
import argparse
import http.client
import json
import sys
from urllib.parse import urlencode
import os
from pathlib import Path
import secrets
import socket
import subprocess
import tempfile

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("release", type=Path)
release = parser.parse_args().release.resolve()
version = subprocess.check_output([release / "bin/kromarec", "--version"], text=True).split()
if version not in (["KromaRec", "0.10.4"], ["KromaRec", "0.10.5"], ["KromaRec", "0.10.6"], ["KromaRec", "0.10.7"], ["KromaRec", "0.10.8"]):
    raise RuntimeError("Expected backend 0.10.4 through 0.10.8")
with tempfile.TemporaryDirectory() as work:
    with socket.socket() as listener:
        listener.bind(("127.0.0.1", 8080 if version[1] in ("0.10.7", "0.10.8") else 0))
        port = listener.getsockname()[1]
    env = {k: v for k, v in os.environ.items() if not k.startswith("KROMAREC_")}
    env.update(KROMAREC_DOMAIN="rec.test", KROMAREC_BIND=f"127.0.0.1:{port}",
               KROMAREC_PASSWORD_SIGNUP="true", KROMAREC_JWT_SECRET=secrets.token_hex(32),
               KROMAREC_DB=str(Path(work) / "client-test.db"), KROMAREC_PHOTON_REGION="eu",
               KROMAREC_PHOTON_REALTIME_APP_ID="7a6eafd9-8a49-47bd-98da-c743525a3e72")
    if version[1] in ("0.10.7", "0.10.8"):
        env["KROMAREC_NETWORK_MODE"] = "local-http"
    process = subprocess.Popen([release / "bin/kromarec"], cwd=release, env=env, stderr=subprocess.PIPE)
    try:
        if b"KromaRec listening" not in process.stderr.readline():
            raise RuntimeError("Disposable server startup failed")
        subprocess.run(["dotnet", "run", "--project", "tests/ProtocolChecks.csproj", "-c", "Release",
                        "--", "--disposable-loopback-port", str(port)],
                       cwd=Path(__file__).resolve().parents[1], check=True, timeout=90)
        if version[1] in ("0.10.7", "0.10.8"):
            sys.path.insert(0, str(release / "tools"))
            from rooms_smoke import HubSocket

            def probe(host, method, path):
                conn = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
                try:
                    conn.request(method, path, headers={"Host": host})
                    reply = conn.getresponse()
                    return reply.status, reply.read()
                finally:
                    conn.close()

            status, body = probe("ns.rec.test:8080", "GET", "/")
            expected = json.loads((Path(__file__).resolve().parents[1] / "config/local-services.json").read_text())
            assert status == 200 and json.loads(body) == expected and len(expected) == 33
            for origin in expected.values():
                status, _ = probe(origin.removeprefix("http://"), "GET", "/")
                assert status < 500, (origin, status)
            print("PASS | exact 33 service origins and HTTP responses (including route errors)")
            for method, route in [("GET", "/api/gameconfigs/v1/all"), ("GET", "/api/config/v1/amplitude"),
                                  ("POST", "/api/gamesight/event")]:
                status, body = probe("api.rec.test:8080", method, route)
                print(method, route, status)
                if method == "GET":
                    assert status == 200 and json.loads(body) is not None
                elif version[1] == "0.10.8":
                    assert status == 200 and not body

            def post(host, route, body="", token=None):
                connection = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
                headers = {"Host": host + ".rec.test:8080", "Content-Type": "application/x-www-form-urlencoded"}
                if token:
                    headers["Authorization"] = "Bearer " + token
                try:
                    connection.request("POST", route, body, headers)
                    response = connection.getresponse()
                    assert response.status == 200, response.status
                    return json.loads(response.read())
                finally:
                    connection.close()

            form = urlencode(dict(grant_type="create_account", password=secrets.token_urlsafe(24), ver="20230414"))
            token = post("auth", "/connect/token", form)["access_token"]
            ticket = post("notify", "/hub/v1/negotiate?negotiateVersion=1", token=token)
            hub = HubSocket(port, token, ticket["connectionToken"], batched=True)
            hub.close()
            print("PASS | local HTTP negotiation, WS upgrade, SignalR OnConnect and ping")
    finally:
        process.terminate()
        process.wait(timeout=15)
