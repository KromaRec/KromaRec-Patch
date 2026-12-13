#!/usr/bin/env python3
"""Check trusted HTTPS discovery and bootstrap from a client-side machine."""
# Adapted from KromaRec 0.10.4 tools/https_preflight.py. See LICENSE-KromaRec-backend.
import argparse
import configparser
from pathlib import Path
import re
import json
import socket
import ssl
from urllib.error import HTTPError, URLError
from urllib.parse import urlsplit
from urllib.request import HTTPSHandler, HTTPRedirectHandler, ProxyHandler, Request, build_opener


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


def unique_fields(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError("duplicate JSON field")
        result[key] = value
    return result


def https_origin(value):
    if (not isinstance(value, str) or "\\" in value or "?" in value or "#" in value
            or any(c.isspace() or ord(c) < 32 for c in value)):
        raise ValueError("expected a bare HTTPS origin")
    parsed = urlsplit(value)
    if (parsed.scheme != "https" or not parsed.hostname or parsed.username is not None
            or parsed.password or parsed.path not in ("", "/")
            or parsed.port == 0 or parsed.query or parsed.fragment):
        raise ValueError("expected a bare HTTPS origin")
    host = parsed.hostname.lower()
    if ":" in host:
        host = "[" + host + "]"
    return "https://" + host + (f":{parsed.port}" if parsed.port not in (None, 443) else "")


def verify(nameserver, match=None, ca=None, tls12=False, all_services=False):
    try:
        context = ssl.create_default_context()
        if ca:
            context.load_verify_locations(cafile=ca)
    except OSError:
        raise ValueError("TLS trust configuration: cannot load CA file") from None
    if tls12:
        context.minimum_version = context.maximum_version = ssl.TLSVersion.TLSv1_2
    opener = build_opener(ProxyHandler({}), NoRedirect(), HTTPSHandler(context=context))

    def fetch(origin, route, label, method="GET", empty=False):
        try:
            with opener.open(Request(origin + route, method=method), timeout=10) as result:
                if empty:
                    if result.status != 200 or result.read(1):
                        raise ValueError(f"{label}: expected empty HTTP 200")
                    print(f"HTTP 200 empty | {label}")
                    return
                if result.status != 200 or result.headers.get_content_type() != "application/json":
                    raise ValueError(f"{label}: expected HTTP 200 application/json")
                body = result.read(2 * 1024 * 1024 + 1)
                if len(body) > 2 * 1024 * 1024:
                    raise ValueError(f"{label}: response exceeds 2 MiB")
                data = json.loads(body, object_pairs_hook=unique_fields)
        except HTTPError as exc:
            exc.close()
            category = "authentication required" if exc.code == 401 else (
                "authorization refused" if exc.code == 403 else "HTTP error")
            raise ValueError(f"{label}: {category} (HTTP {exc.code})") from None
        except URLError as exc:
            if isinstance(exc.reason, ssl.SSLCertVerificationError):
                code = exc.reason.verify_code
                if code in (62, 64):
                    reason = "TLS hostname mismatch"
                elif code in (9, 10):
                    reason = "TLS certificate outside validity period"
                elif code in (2, 18, 19, 20, 21, 27):
                    reason = "TLS certificate trust chain failed"
                else:
                    reason = f"TLS certificate verification failed (code {code})"
            elif isinstance(exc.reason, socket.gaierror):
                reason = "DNS resolution failed"
            elif isinstance(exc.reason, ConnectionRefusedError):
                reason = "TCP connection refused"
            elif isinstance(exc.reason, ssl.SSLError):
                reason = "TLS handshake failed"
            elif isinstance(exc.reason, TimeoutError):
                reason = "transport timeout"
            elif isinstance(exc.reason, OSError):
                reason = "TCP connection failed"
            else:
                reason = "transport error"
            raise ValueError(f"{label}: {reason}") from None
        except (OSError, UnicodeError, json.JSONDecodeError, RecursionError) as exc:
            raise ValueError(f"{label}: {type(exc).__name__}") from None
        print(f"HTTP 200 JSON | {label}")
        return data

    discovery = fetch(https_origin(nameserver), "/", "HTTPS discovery")
    labels = "Accounts AI API Auth Cards CDN Chat Clubs CMS Commerce Data Discovery Econ Geo Images Leaderboard Link Lists Matchmaking Moderation Notifications PlatformNotifications PlayerSettings RoomComments RoomieIntegrations Rooms Storage Strings StringsCDN Studio Thorn Videos WWW".split()
    if not isinstance(discovery, dict) or not all(isinstance(discovery.get(key), str) for key in labels):
        raise ValueError("discovery: missing required service origin")
    origins = {key: https_origin(value) for key, value in discovery.items()}
    if len(set(origins.values()) | {https_origin(nameserver)}) != len(origins) + 1:
        raise ValueError("discovery: duplicate service origin")
    if match is not None and origins["Matchmaking"] != https_origin(match):
        raise ValueError("discovery: Matchmaking differs from configured MatchUrl")
    # Verify the credential destinations before login without sending credentials.
    services = labels if all_services else ("Auth", "Accounts", "Matchmaking")
    for service in services:
        target = urlsplit(origins[service])
        try:
            with socket.create_connection((target.hostname, target.port or 443), timeout=10) as raw:
                with context.wrap_socket(raw, server_hostname=target.hostname) as channel:
                    print(f"{channel.version()} | {service} certificate accepted")
        except ssl.SSLCertVerificationError as exc:
            raise ValueError(f"{service}: certificate verification failed ({exc.verify_code})") from None
        except ssl.SSLError:
            raise ValueError(f"{service}: TLS handshake failed") from None
        except socket.gaierror:
            raise ValueError(f"{service}: DNS resolution failed") from None
        except OSError:
            raise ValueError(f"{service}: TCP or TLS connection failed") from None
    status = fetch(origins["API"], "/api/versioncheck/v4?v=20230414", "versioncheck")
    if not isinstance(status, dict) or status.get("VersionStatus") != 0:
        raise ValueError("versioncheck: server does not accept 20230414")
    fetch(origins["API"], "/api/config/v2", "initial config")
    configs = fetch(origins["API"], "/api/gameconfigs/v1/all", "game configs")
    if not isinstance(configs, list) or not configs:
        raise ValueError("empty game configuration")
    if not isinstance(fetch(origins["API"], "/api/config/v1/amplitude", "amplitude config"), dict):
        raise ValueError("invalid amplitude configuration")
    fetch(origins["API"], "/api/gamesight/event", "empty Gamesight ACK", "POST", empty=True)
    fetch(origins["Accounts"], "/emojiConfig/whitelistedEmojis", "emoji config")
    fetch(origins["CDN"], "/config/LoadingScreenTipData", "CDN loading tips")
    room = fetch(origins["Rooms"], "/rooms/13", "Orientation room")
    if (not isinstance(room, dict) or room.get("RoomId") != 13
            or not isinstance(room.get("SubRooms"), list)
            or not any(isinstance(subroom, dict) and subroom.get("UnitySceneId")
                       == "c79709d8-a31b-48aa-9eb8-cc31ba9505e8"
                       for subroom in room.get("SubRooms", []))):
        raise ValueError("Orientation room: expected the 20230414 scene")
    negotiation = fetch(origins["Notifications"], "/hub/v1/negotiate?negotiateVersion=1",
                        "SignalR negotiation", method="POST")
    if (not isinstance(negotiation, dict) or negotiation.get("negotiateVersion") != 1
            or not isinstance(negotiation.get("connectionToken"), str)
            or not negotiation["connectionToken"]
            or not isinstance(negotiation.get("availableTransports"), list)
            or not any(isinstance(transport, dict) and transport.get("transport") == "WebSockets"
                       and isinstance(transport.get("transferFormats"), list)
                       and "Text" in transport["transferFormats"]
                       for transport in negotiation.get("availableTransports", []))):
        raise ValueError("SignalR negotiation: expected a text WebSocket transport")
    print("PASS | HTTPS startup preflight")
    return origins


def prepare_profile(destination, nameserver, photon_host, match=None):
    """Export a new config only after normal trust and every origin pass."""
    if not photon_host or len(photon_host) > 253 or not all(
        re.fullmatch(r"[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?", label)
        for label in photon_host.split(".")
    ):
        raise ValueError("provide a Photon host name or IPv4 address without a port")
    if Path(destination).exists():
        raise ValueError("output exists, choose a new profile filename")
    ns = https_origin(nameserver)
    origins = verify(ns, match, all_services=True)
    profile = configparser.ConfigParser(interpolation=None)
    profile.optionxform = str
    with (Path(__file__).resolve().parents[1] / "config/https.cfg").open() as source:
        profile.read_file(source)
    profile["Backend"]["BaseUrl"] = ns
    profile["Backend"]["MatchUrl"] = origins["Matchmaking"]
    profile["Photon"]["NameServerHost"] = photon_host
    with Path(destination).open("x", encoding="utf-8") as output:
        profile.write(output)
    print("PASS | new HTTPS profile written. No installed config changed.")



if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("nameserver", help="Backend.BaseUrl")
    parser.add_argument("--match-url", help="Optional expected HTTPS Matchmaking origin")
    parser.add_argument("--ca", help="optional trusted CA PEM used for the preflight")
    parser.add_argument("--tls12", action="store_true", help="test TLS 1.2 with normal trust and hostname checks")
    parser.add_argument("--all-services", action="store_true", help="check TLS for all required service origins advertised by the trusted directory")
    parser.add_argument("--write-profile", help="new .cfg output after mandatory TLS and API checks")
    parser.add_argument("--photon-host", help="independent UDP NameServer for the exported profile")
    args = parser.parse_args()
    try:
        if args.write_profile:
            if args.ca or args.tls12:
                parser.error("production export uses system trust and default TLS negotiation")
            prepare_profile(args.write_profile, args.nameserver, args.photon_host, args.match_url)
        else:
            verify(args.nameserver, args.match_url, args.ca, args.tls12, args.all_services)
    except (ValueError, OSError) as exc:
        parser.exit(1, f"FAIL | {exc}\n")
