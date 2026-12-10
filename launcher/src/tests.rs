use super::*;
#[test]
fn reject_ambiguous_origins() {
    for value in [
        "http://localhost",
        "https://u:p@host",
        "https://@host",
        "https://host/?x",
        "https://host/#",
        "https://host/path",
        "https://host/%2e",
        "https://host\\other",
        " https://host",
        "https:///host",
        "https://ho\nst",
        "https://host:99999",
    ] {
        assert!(server::origin(value).is_err(), "{value}");
    }
    assert_eq!(
        server::origin("https://NS.Example:443/").unwrap().as_str(),
        "https://ns.example/"
    );
    assert!(server::origin("https://[::1]:8443").is_ok());
}
#[test]
fn default_and_custom_selection() {
    let mut c = Config::default();
    assert!(c.server(None).is_err());
    c.custom_origin = "https://custom.test".into();
    assert_eq!(
        c.server(Some("https://default.test")).unwrap().host_str(),
        Some("default.test")
    );
    c.custom_server = true;
    assert_eq!(c.server(None).unwrap().host_str(), Some("custom.test"));
}
#[test]
fn theme_persistence_and_atomic_replacement() {
    let dir = tempfile::tempdir().unwrap();
    let path = dir.path().join("sub/settings.toml");
    let mut c = Config::read(&path).unwrap();
    assert_eq!(c.appearance.mode, Mode::Dark);
    c.save(&path).unwrap();
    c.appearance
        .themes
        .insert("Aurora".into(), theme::palette(true));
    c.appearance.mode = Mode::Custom;
    c.appearance.selected = "Aurora".into();
    c.save(&path).unwrap();
    let actual = Config::read(&path).unwrap();
    assert_eq!(actual.appearance.selected, "Aurora");
    assert_eq!(actual.appearance.themes["Aurora"], theme::palette(true));
    c.appearance.selected = "missing".into();
    assert!(c.save(&path).is_err());
    assert_eq!(Config::read(&path).unwrap().appearance.mode, Mode::Custom);
}
#[test]
fn reject_corruption_and_unreadable_palettes() {
    let dir = tempfile::tempdir().unwrap();
    let path = dir.path().join("settings.toml");
    std::fs::write(&path, "[broken").unwrap();
    assert!(Config::read(&path).is_err());
    for light in [true, false] {
        theme::validate(&theme::palette(light)).unwrap();
    }
    let mut colors = theme::palette(false);
    colors[3] = colors[0].clone();
    assert!(theme::validate(&colors).is_err());
    for hex in ["#café00", "123456", "#abcd", "#ffffff00"] {
        assert!(theme::rgb(hex).is_err());
    }
}

#[test]
fn launcher_callbacks_save_preview_restore_and_reopen() {
    i_slint_backend_testing::init_no_event_loop();
    let dir = tempfile::tempdir().unwrap();
    let path = dir.path().join("settings.toml");
    let ui = Launcher::new().unwrap();
    configure(&ui, path.clone());
    ui.show().unwrap();
    assert_eq!(ui.get_mode(), 0);
    ui.invoke_appearance(3);
    ui.invoke_edit(5, "#6DF7EA".into());
    assert_eq!(
        ui.global::<Theme>().get_button(),
        slint::Color::from_rgb_u8(109, 247, 234)
    );
    ui.invoke_save_theme("Tide".into());
    ui.invoke_appearance(1);
    ui.invoke_appearance(3);
    ui.invoke_load_theme("Tide".into());
    ui.invoke_edit(5, "#ZZZZZZ".into());
    ui.invoke_save_theme("Broken".into());
    assert!(!Config::read(&path)
        .unwrap()
        .appearance
        .themes
        .contains_key("Broken"));
    ui.invoke_reset(5);
    assert_eq!(
        ui.global::<Theme>().get_button(),
        slint::Color::from_rgb_u8(125, 226, 255)
    );
    ui.set_custom(true);
    ui.set_address("https://ns.example.org".into());
    ui.invoke_save();
    ui.hide().unwrap();
    let next = Launcher::new().unwrap();
    configure(&next, path);
    assert_eq!(next.get_mode(), 3);
    assert!(next.get_custom());
    assert_eq!(
        next.global::<Theme>().get_button(),
        slint::Color::from_rgb_u8(109, 247, 234)
    );
}

#[test]
fn changing_servers_clears_reviewed_destinations_and_profile() {
    i_slint_backend_testing::init_no_event_loop();
    let d = tempfile::tempdir().unwrap();
    let ui = Launcher::new().unwrap();
    configure(&ui, d.path().join("settings.toml"));
    ui.set_profile_origin("https://accounts.one.test".into());
    ui.set_auth_origin("https://auth.one.test".into());
    ui.set_account("Player A".into());
    ui.set_password("fixture".into());
    ui.set_custom(true);
    ui.set_address("https://ns.two.test".into());
    ui.invoke_save();
    assert!(ui.get_password().is_empty());
    assert!(ui.get_auth_origin().is_empty());
    assert!(ui.get_profile_origin().is_empty());
    assert_eq!(ui.get_account(), "Signed out");
}

#[test]
#[ignore = "requires a disposable HTTPS KromaRec instance and test account"]
fn live_discovery_and_profile() {
    let origin = server::origin(&std::env::var("KR_TEST_NS").unwrap()).unwrap();
    server::check(&origin).unwrap();
    let hosts = server::account_hosts(&origin).unwrap();
    let password = std::env::var("KR_TEST_PASSWORD").unwrap();
    let name = std::env::var("KR_TEST_USERNAME").unwrap();
    assert!(server::profile(&hosts, &name, "incorrect-password").is_err());
    assert!(server::profile(&hosts, &name, &password)
        .unwrap()
        .starts_with(&name));
    let saved = server::restore(&hosts).unwrap();
    assert!(saved.starts_with(&name));
    let mut switched = hosts.clone();
    switched.discovery = server::origin("https://different.test").unwrap();
    assert!(server::restore(&switched).is_err());
    assert!(server::logout(&hosts).unwrap().contains("acknowledged"));
    assert!(server::restore(&hosts).is_err());
}

#[test]
fn offline_failure_and_vault_namespaces() {
    use server::{origin, AccountHosts};
    let closed = std::net::TcpListener::bind("127.0.0.1:0").unwrap();
    let dest = origin(&format!("https://{}", closed.local_addr().unwrap())).unwrap();
    drop(closed);
    assert!(server::check(&dest).is_err());
    let base = AccountHosts {
        discovery: dest,
        auth: origin("https://auth.test").unwrap(),
        accounts: origin("https://accounts.test").unwrap(),
        matchmaking: origin("https://match.test").unwrap(),
    };
    for change in 0..4 {
        let mut h = base.clone();
        let other = origin("https://other.test").unwrap();
        match change {
            0 => h.discovery = other,
            1 => h.auth = other,
            2 => h.accounts = other,
            _ => h.matchmaking = other,
        }
        assert_ne!(base.key(), h.key());
    }
}
