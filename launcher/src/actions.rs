use super::*;
fn run<T: Send + 'static>(
    ui: &Launcher,
    message: &str,
    work: impl FnOnce() -> Result<T, String> + Send + 'static,
    finish: impl FnOnce(&Launcher, T) + Send + 'static,
) {
    if ui.get_busy() {
        return;
    }
    ui.set_busy(true);
    ui.set_status(message.into());
    let weak = ui.as_weak();
    std::thread::spawn(move || {
        let result = work();
        let _ = weak.upgrade_in_event_loop(move |ui| {
            ui.set_busy(false);
            match result {
                Ok(v) => finish(&ui, v),
                Err(e) => ui.set_status(e.into()),
            }
        });
    });
}
pub fn clear_account(ui: &Launcher) {
    ui.set_account("Signed out".into());
    ui.set_password("".into());
    ui.set_username("".into());
    ui.set_auth_origin("".into());
    ui.set_profile_origin("".into());
    ui.set_match_origin("".into());
}
pub fn bind(ui: &Launcher, state: &Rc<RefCell<App>>) {
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_install(move || {
        let ui = w.unwrap();
        let c = s.borrow().config.clone();
        let ns = c.server(OFFICIAL).ok();
        let photon = install::Photon {
            host: ui.get_photon_host().to_string(),
            port: ui.get_photon_port().to_string(),
            region: ui.get_photon_region().to_string(),
            app: ui.get_photon_app().to_string(),
        };
        run(
            &ui,
            "Verifying game files and building the local patch…",
            move || {
                install::install(&c, ns.as_ref(), photon)?;
                install::installed(&c.game_dir)
            },
            |ui, version| {
                ui.set_patch(version.into());
                ui.set_status("Patch installed. Existing configuration preserved.".into());
            },
        );
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_apply_server(move || {
        let ui = w.unwrap();
        let c = s.borrow().config.clone();
        let ns = match c.server(OFFICIAL) {
            Ok(ns) => ns,
            Err(e) => {
                ui.set_status(e.into());
                return;
            }
        };
        run(
            &ui,
            "Validating server and updating patch configuration…",
            move || install::configure_server(&c, &ns),
            |ui, ()| {
                ui.set_status("Patch server URLs saved. Restart Rec Room to apply.".into());
            },
        );
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_review_account(move || {
        let ui = w.unwrap();
        let ns = match s.borrow().config.server(OFFICIAL) {
            Ok(ns) => ns,
            Err(e) => {
                ui.set_status(e.into());
                return;
            }
        };
        run(
            &ui,
            "Looking up sign-in destinations…",
            move || server::account_hosts(&ns),
            |ui, hosts| {
                ui.set_auth_origin(hosts.auth.to_string().into());
                ui.set_profile_origin(hosts.accounts.to_string().into());
                ui.set_match_origin(hosts.matchmaking.to_string().into());
                ui.set_status("Check the destinations before entering your credentials.".into());
            },
        );
    });
    let make_hosts = |ui: &Launcher| -> Option<server::AccountHosts> {
        Some(server::AccountHosts {
            discovery: server::origin(ui.get_destination().as_str()).ok()?,
            auth: server::origin(ui.get_auth_origin().as_str()).ok()?,
            accounts: server::origin(ui.get_profile_origin().as_str()).ok()?,
            matchmaking: server::origin(ui.get_match_origin().as_str()).ok()?,
        })
    };
    let w = ui.as_weak();
    ui.on_signin(move |restore| {
        let ui = w.unwrap();
        let Some(hosts) = make_hosts(&ui) else {
            return;
        };
        if ui.get_busy() { return; }
        ui.set_account("Signed out".into());
        let username = ui.get_username().to_string();
        let password = ui.get_password().to_string();
        ui.set_password("".into());
        run(
            &ui,
            "Retrieving account profile…",
            move || {
                if restore {
                    server::restore(&hosts)
                } else {
                    server::profile(&hosts, &username, &password)
                }
            },
            |ui, name| {
                ui.set_username("".into());
                ui.set_account(name.into());
                ui.set_status("Signed in to the reviewed server.".into());
            },
        );
    });
    let w = ui.as_weak();
    ui.on_forget(move || {
        let ui = w.unwrap();
        if let Some(hosts) = make_hosts(&ui) {
            run(
                &ui,
                "Signing out…",
                move || server::logout(&hosts),
                |ui, message| {
                    clear_account(ui);
                    ui.set_status(message.into());
                },
            );
        } else {
            clear_account(&ui);
        }
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_verify_game(move || {
        let ui = w.unwrap();
        let config = s.borrow().config.clone();
        run(
            &ui,
            "Checking the selected installation…",
            move || game::verify_local(&config.game_dir, &config.manifest, config.game_dir.join("BepInEx/interop").exists()),
            |ui, message| {
                ui.set_game_state("Local check passed".into());
                ui.set_status(message.into());
            },
        );
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_rollback(move || {
        let ui = w.unwrap();
        let config = s.borrow().config.clone();
        run(
            &ui,
            "Restoring the previous managed DLL…",
            move || install::rollback(&config),
            |ui, v| {
                ui.set_patch(v.into());
                ui.set_status("Previous DLL restored. Configuration preserved.".into());
            },
        );
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_loader(move |local| {
        let ui = w.unwrap();
        let config = s.borrow().config.clone();
        #[cfg(windows)]
        let path = if local {
            rfd::FileDialog::new().add_filter("BepInEx ZIP", &["zip"]).pick_file()
        } else {None};
        #[cfg(not(windows))]
        let path = None::<PathBuf>;
        if local && path.is_none() {return;}
        let weak = ui.as_weak();
        run(&ui, "Verifying the selected game…",
            move || {
                loader::install(&config, path.as_deref(), |stage| {
                    let msg = stage.to_owned();
                    let _ = weak.upgrade_in_event_loop(move |ui| ui.set_status(msg.into()));
                })
            },
            |ui, ()| {
                ui.set_loader_state("Verified loader files".into());
                ui.set_status("Loader ready. Start the game in Steam once to generate interop, then close it.".into());
            },
        );
    });
}
