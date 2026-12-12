use std::{io::Read, time::Duration};
use url::Url;
pub fn origin(raw: &str) -> Result<Url, String> {
    let error = "Use HTTPS or http://ns.rec.test:8080 for isolated test accounts.";
    let authority = if let Some(local) = raw.strip_prefix("http://") {
        let label = local.trim_end_matches('/').strip_suffix(".rec.test:8080").ok_or(error)?;
        if label.is_empty() || !label.bytes().all(|b| b.is_ascii_lowercase() || b == b'-') {
            return Err(error.into());
        }
        local
    } else {
        raw.strip_prefix("https://").ok_or(error)?
    };
    let authority = authority.strip_suffix('/').unwrap_or(authority);
    if authority.is_empty()
        || authority.contains(['@', '/', '?', '#', '\\', '%'])
        || raw.chars().any(|c| c.is_whitespace() || c.is_control())
    {
        return Err(error.into());
    }
    let url = Url::parse(raw).map_err(|_| error)?;
    if url.host().is_none() || url.port() == Some(0) {
        return Err(error.into());
    }
    Ok(url)
}
pub(crate) fn agent() -> Result<ureq::Agent, String> {
    let tls = native_tls::TlsConnector::new().map_err(|_| "Could not initialize system TLS.")?;
    let client = ureq::AgentBuilder::new()
        .resolver(|netloc: &str| {
            use std::net::ToSocketAddrs;
            let addresses: Vec<_> = netloc.to_socket_addrs()?.collect();
            if netloc.ends_with(".rec.test:8080") && addresses.iter().any(|a| {
                !matches!(a.ip(), std::net::IpAddr::V4(ip) if ip.is_loopback() || ip.octets() == [192,168,1,219])
            }) {
                return Err(std::io::ErrorKind::PermissionDenied.into());
            }
            Ok(addresses)
        })
        .redirects(0)
        .timeout(Duration::from_secs(10))
        .tls_connector(std::sync::Arc::new(tls))
        .build();
    Ok(client)
}
fn response_json(r: ureq::Response) -> Result<serde_json::Value, String> {
    if r.status() != 200
        || r.header("Content-Type")
            .unwrap_or("")
            .split(';')
            .next()
            .unwrap_or("")
            .trim()
            != "application/json"
    {
        return Err("Expected HTTP 200 and a JSON response.".into());
    }
    let mut body = Vec::new();
    r.into_reader()
        .take(65537)
        .read_to_end(&mut body)
        .map_err(|_| "Response interrupted.")?;
    if body.len() > 65536 {
        return Err("Response exceeds 64 KiB.".into());
    }
    serde_json::from_slice(&body).map_err(|_| "Invalid response JSON.".into())
}

fn get_json(client: &ureq::Agent, url: &Url) -> Result<serde_json::Value, String> {
    response_json(
        client
            .get(url.as_str())
            .call()
            .map_err(|_| "Request failed. Check DNS, certificate and server status.")?,
    )
}
pub fn check(discovery: &Url) -> Result<Url, String> {
    diagnostics(discovery, &mut None)
}
pub fn diagnostics(discovery: &Url, version: &mut Option<String>) -> Result<Url, String> {
    let client = agent()?;
    probe(discovery, |url| {
        let response = client.get(url.as_str()).call().map_err(|e| match e {
            ureq::Error::Status(n, _) => {
                format!("Server returned HTTP {n}. Check the saved discovery address and route.")
            }
            _ => "Connection failed. Check DNS, server availability and Windows certificate trust."
                .into(),
        })?;
        if url == discovery {
            *version = response
                .header("Server")
                .and_then(|v| v.strip_prefix("KromaRec/"))
                .filter(|v| {
                    v.len() <= 32
                        && !v.is_empty()
                        && v.bytes().all(|b| b.is_ascii_digit() || b == b'.')
                })
                .map(str::to_owned);
        }
        response_json(response)
    })
}

fn validate_origins(ns: &Url, doc: &serde_json::Value) -> Result<(), String> {
    if ns.scheme() == "http" {
        let expected: serde_json::Value = serde_json::from_str(include_str!("../../config/local-services.json"))
            .map_err(|_| "Invalid embedded development directory.")?;
        let secure: serde_json::Value = serde_json::from_str(include_str!("../../config/local-tls-services.json"))
            .map_err(|_| "Invalid embedded TLS directory.")?;
        if ns.as_str() != "http://ns.rec.test:8080/" || (doc != &expected && doc != &secure) {
            return Err("Unexpected local HTTP directory. Use the isolated 0.10.8 server.".into());
        }
        return Ok(());
    }
    let map = doc.as_object().ok_or("Invalid service directory.")?;
    let mut origins = std::collections::HashSet::from([ns.clone()]);
    for value in map.values() {
        let url = origin(value.as_str().ok_or("Invalid service origin.")?)?;
        if url.scheme() != ns.scheme() || !origins.insert(url) {
            return Err("Conflicting service origins in discovery.".into());
        }
    }
    Ok(())
}

fn probe(
    discovery: &Url,
    mut json: impl FnMut(&Url) -> Result<serde_json::Value, String>,
) -> Result<Url, String> {
    let doc = json(discovery)?;
    validate_origins(discovery, &doc)?;
    let service = |key: &str| {
        origin(
            doc[key]
                .as_str()
                .ok_or_else(|| format!("Missing {key} service."))?,
        )
    };
    let api = service("API")?;
    let match_url = service("Matchmaking")?;
    for key in [
        "Auth",
        "Accounts",
        "Rooms",
        "Notifications",
        "PlayerSettings",
        "CDN",
    ] {
        service(key)?;
    }
    let path = api.join("api/versioncheck/v4?v=20230414").unwrap();
    if json(&path)?["VersionStatus"].as_u64() != Some(0) {
        return Err("Server did not accept build 20230414.".into());
    }
    Ok(match_url)
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn discovery_drives_only_the_version_request() {
        let ns = origin("https://ns.test").unwrap();
        let mut services = serde_json::json!({
            "API":"https://api.test", "Matchmaking":"https://match.test",
            "Accounts":"https://accounts.test", "Auth":"https://auth.test",
            "Rooms":"https://rooms.test", "Notifications":"https://notify.test",
            "PlayerSettings":"https://settings.test", "CDN":"https://cdn.test"
        });
        let check = |services: &serde_json::Value, verdict: serde_json::Value| {
            probe(&ns, |url| match url.as_str() {
                "https://ns.test/" => Ok(services.clone()),
                "https://api.test/api/versioncheck/v4?v=20230414" => Ok(verdict.clone()),
                _ => panic!("unexpected URL"),
            })
        };
        let ok = serde_json::json!({"VersionStatus":0});
        assert_eq!(
            check(&services, ok.clone()).unwrap().as_str(),
            "https://match.test/"
        );
        for invalid in [
            serde_json::json!({"VersionStatus":1}),
            serde_json::json!({"VersionStatus":"0"}),
            serde_json::json!({}),
        ] {
            assert!(check(&services, invalid).is_err());
        }
        services["Auth"] = "https://ACCOUNTS.test:443/".into();
        assert!(check(&services, ok.clone()).is_err());
        services["Auth"] = "https://ns.test".into();
        assert!(check(&services, ok.clone()).is_err());
        services["Auth"] = "http://auth.test".into();
        assert!(check(&services, ok).is_err());
    }
}

#[derive(Clone)]
pub struct AccountHosts {
    pub discovery: Url,
    pub matchmaking: Url,
    pub auth: Url,
    pub accounts: Url,
}
pub fn account_hosts(ns: &Url) -> Result<AccountHosts, String> {
    let doc = get_json(&agent()?, ns)?;
    validate_origins(ns, &doc)?;
    Ok(AccountHosts {
        discovery: ns.clone(),
        matchmaking: origin(
            doc["Matchmaking"]
                .as_str()
                .ok_or("Missing Matchmaking service.")?,
        )?,
        auth: origin(doc["Auth"].as_str().ok_or("Missing Auth service.")?)?,
        accounts: origin(
            doc["Accounts"]
                .as_str()
                .ok_or("Missing Accounts service.")?,
        )?,
    })
}
pub fn profile(hosts: &AccountHosts, user: &str, password: &str) -> Result<String, String> {
    if user.trim().is_empty() || password.is_empty() {
        return Err("Enter your KromaRec username and password.".into());
    }
    let agent = agent()?;
    let login = hosts.auth.join("connect/token").unwrap();
    let token = response_json(
        agent
            .post(login.as_str())
            .send_form(&[
                ("grant_type", "password"),
                ("username", user),
                ("password", password),
                ("ver", "20230414"),
            ])
            .map_err(|_| "Sign-in failed. Check credentials and authentication service.")?,
    )?;
    let bearer = token["access_token"]
        .as_str()
        .filter(|v| !v.is_empty() && v.bytes().all(|b| b.is_ascii_graphic()))
        .ok_or("Auth response lacks a valid access token.")?;
    let name = lookup(hosts, bearer)?;
    crate::vault::store(&hosts.key(), bearer)?;
    Ok(name)
}
impl AccountHosts {
    pub fn key(&self) -> String {
        use sha2::{Digest, Sha256};
        let identity = format!(
            "{}\n{}\n{}\n{}",
            self.discovery, self.auth, self.accounts, self.matchmaking
        );
        format!(
            "KromaRec/Launcher/{:x}",
            Sha256::digest(identity.as_bytes())
        )
    }
}
pub fn restore(hosts: &AccountHosts) -> Result<String, String> {
    lookup(hosts, &crate::vault::load(&hosts.key())?)
}
pub fn logout(hosts: &AccountHosts) -> Result<String, String> {
    let key = hosts.key();
    let token = crate::vault::load(&key);
    crate::vault::remove(&key)?;
    let Ok(token) = token else {
        return Ok("Local sign-in cleared.".into());
    };
    let sent = agent().and_then(|a| {
        a.post(hosts.matchmaking.join("player/logout").unwrap().as_str())
            .set("Authorization", &format!("Bearer {token}"))
            .send_form(&[])
            .map(|r| r.status() == 200)
            .map_err(|_| "Logout request failed.".to_owned())
    });
    Ok(if matches!(sent, Ok(true)) {
        "Signed out. Matchmaking logout acknowledged."
    } else {
        "Signed out locally. The server could not confirm logout."
    }
    .into())
}
fn lookup(hosts: &AccountHosts, bearer: &str) -> Result<String, String> {
    let agent = agent()?;
    let me = hosts.accounts.join("account/me").unwrap();
    let account = response_json(
        agent
            .get(me.as_str())
            .set("Authorization", &format!("Bearer {bearer}"))
            .call()
            .map_err(|_| "Profile request failed. Check the account service.")?,
    )?;
    let name = account["displayName"]
        .as_str()
        .or_else(|| account["username"].as_str())
        .filter(|s| !s.is_empty() && s.len() <= 128 && !s.chars().any(char::is_control))
        .ok_or("Invalid account display name.")?;
    Ok(format!(
        "{name} · #{}",
        account["accountId"].as_u64().ok_or("Invalid account ID.")?
    ))
}

#[test]
fn isolated_http_directory() {
    let ns = origin("http://ns.rec.test:8080").unwrap();
    let mut doc: serde_json::Value = serde_json::from_str(include_str!("../../config/local-services.json")).unwrap();
    assert!(validate_origins(&ns, &doc).is_ok());
    assert!(validate_origins(&origin("https://ns.rec.test").unwrap(), &doc).is_err());
    assert!(origin("http://ns.example.org:8080").is_err());
    let mut tls: serde_json::Value = serde_json::from_str(include_str!("../../config/local-tls-services.json")).unwrap();
    assert!(validate_origins(&ns, &tls).is_ok());
    tls["API"] = doc["API"].clone();
    assert!(validate_origins(&ns, &tls).is_err());
    doc["Auth"] = "http://other.rec.test:8080".into();
    assert!(validate_origins(&ns, &doc).is_err());
}
