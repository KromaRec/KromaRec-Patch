#![cfg_attr(all(windows, not(debug_assertions)), windows_subsystem = "windows")]
mod actions;
mod config;
mod game;
mod install;
mod loader;
mod patch_source;
#[cfg(windows)]
mod pe_version;
mod platform;
mod server;
#[cfg(test)]
mod tests;
mod theme;
mod vault;

use config::Config;
use slint::{ComponentHandle, ModelRc, SharedString, VecModel};
use std::{cell::RefCell, path::PathBuf, rc::Rc};
use theme::{Colors, Mode};
slint::include_modules!();
const OFFICIAL: Option<&str> = match option_env!("KROMAREC_OFFICIAL_DISCOVERY") {
    Some(v) => Some(v),
    None => Some("https://ns.rec.test"),
};
const MODES: [Mode; 4] = [Mode::Dark, Mode::Light, Mode::System, Mode::Custom];

struct App {
    config: Config,
    path: PathBuf,
    draft: Colors,
    read_error: Option<String>,
}
impl App {
    fn store(&mut self, next: Config) -> Result<(), String> {
        if let Some(e) = &self.read_error {
            return Err(format!("Repair settings.toml before saving: {e}"));
        }
        next.save(&self.path)?;
        self.config = next;
        Ok(())
    }
}
fn model(items: impl IntoIterator<Item = impl AsRef<str>>) -> ModelRc<SharedString> {
    Rc::new(VecModel::from(
        items
            .into_iter()
            .map(|v| SharedString::from(v.as_ref()))
            .collect::<Vec<_>>(),
    ))
    .into()
}
fn paint(ui: &Launcher, colors: &Colors) {
    let [bg, surface, accent, fg, muted, button, border] = colors.each_ref().map(|v| {
        let [r, g, b] = theme::rgb(v).unwrap();
        slint::Color::from_rgb_u8(r, g, b)
    });
    ui.invoke_style_controls(theme::ink(&colors[1]) == "#000000");
    let t = ui.global::<Theme>();
    t.set_bg(bg);
    t.set_surface(surface);
    t.set_accent(accent);
    t.set_fg(fg);
    t.set_muted(muted);
    t.set_button(button);
    t.set_border(border);
    let [r, g, b] = theme::rgb(theme::ink(&colors[5])).unwrap();
    t.set_ink(slint::Color::from_rgb_u8(r, g, b));
}
fn refresh(ui: &Launcher, app: &App) {
    let c = &app.config;
    ui.set_destination(
        match c.server(OFFICIAL) {
            Ok(s) => s.to_string(),
            Err(_) if !c.custom_server => "Official address not configured".into(),
            Err(e) => e,
        }
        .into(),
    );
    ui.set_saved_game(c.game_dir.to_string_lossy().as_ref().into());
    ui.set_patch(install::installed(&c.game_dir).unwrap_or_else(|e| e).into());
    ui.set_game_state(
        if !c.game_dir.is_absolute() {
            "Select a folder in Settings"
        } else if game::CORE.iter().all(|f| c.game_dir.join(f).is_file()) {
            "Core files present"
        } else {
            "Incomplete installation"
        }
        .into(),
    );
    ui.set_loader_state(
        if install::loader_present(&c.game_dir) {
            "Detected"
        } else {
            "Missing components"
        }
        .into(),
    );
    ui.set_names(model(c.appearance.themes.keys()));
}
fn palette_for(ui: &Launcher, mode: Mode, draft: &Colors) -> Colors {
    if mode == Mode::System {
        ui.invoke_style_controls(false);
    }
    if mode == Mode::Custom {
        draft.clone()
    } else {
        theme::palette(mode == Mode::Light || (mode == Mode::System && ui.get_system_light()))
    }
}
fn report(ui: &Launcher, result: Result<(), String>, success: &str) {
    ui.set_status(result.err().unwrap_or_else(|| success.into()).into());
}
fn main() -> Result<(), Box<dyn std::error::Error>> {
    let ui = Launcher::new()?;
    let root = std::env::var_os("LOCALAPPDATA")
        .or_else(|| std::env::var_os("XDG_CONFIG_HOME"))
        .map(PathBuf::from)
        .or_else(|| std::env::var_os("HOME").map(|p| PathBuf::from(p).join(".config")))
        .ok_or("Missing user configuration directory")?;
    let path = root.join("KromaRec/Launcher/settings.toml");
    configure(&ui, path);
    ui.run()?;
    Ok(())
}

fn configure(ui: &Launcher, path: PathBuf) {
    let (mut config, read_error) = match Config::read(&path) {
        Ok(c) => (c, None),
        Err(e) => (Config::default(), Some(e)),
    };
    if config.game_dir.as_os_str().is_empty() {
        config.game_dir = game::detect().unwrap_or_default();
    }
    let a = &config.appearance;
    let draft = a
        .themes
        .get(&a.selected)
        .cloned()
        .unwrap_or_else(|| theme::palette(false));
    ui.set_roles(model(theme::ROLES));
    ui.set_values(model(&draft));
    ui.set_theme_name(a.selected.as_str().into());
    ui.set_mode(MODES.iter().position(|m| *m == a.mode).unwrap() as i32);
    paint(ui, &palette_for(ui, a.mode, &draft));
    ui.set_game(config.game_dir.to_string_lossy().as_ref().into());
    ui.set_manifest(config.manifest.to_string_lossy().as_ref().into());
    ui.set_custom(config.custom_server);
    ui.set_address(config.custom_origin.as_str().into());
    ui.set_auto_exit(config.exit_after_launch);
    ui.set_status(
        read_error
            .as_ref()
            .map(|e| format!("Settings could not be loaded: {e}"))
            .unwrap_or_else(|| "Ready".into())
            .into(),
    );
    let state = Rc::new(RefCell::new(App {
        config,
        path,
        draft,
        read_error,
    }));
    refresh(ui, &state.borrow());
    actions::bind(ui, &state);
    let w = ui.as_weak();
    ui.on_browse(move |manifest| {
        #[cfg(windows)]
        if let Some(ui) = w.upgrade() {
            let d = rfd::FileDialog::new();
            if manifest {
                if let Some(p) = d.add_filter("Depot manifest", &["txt"]).pick_file() {
                    ui.set_manifest(p.to_string_lossy().as_ref().into())
                }
            } else if let Some(p) = d.pick_folder() {
                ui.set_game(p.to_string_lossy().as_ref().into())
            }
        }
        #[cfg(not(windows))]
        {
            let _ = manifest;
            if let Some(ui) = w.upgrade() {
                ui.set_status("Enter an absolute path in the field.".into());
            }
        }
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_save(move || {
        let ui = w.unwrap();
        if ui.get_busy() { return; }
        let mut app = s.borrow_mut();
        let mut next = app.config.clone();
        next.game_dir = PathBuf::from(ui.get_game().as_str());
        next.manifest = PathBuf::from(ui.get_manifest().as_str());
        next.custom_server = ui.get_custom();
        next.custom_origin = ui.get_address().trim().into();
        next.exit_after_launch = ui.get_auto_exit();
        if !next.custom_server {
            next.custom_origin.clear();
            ui.set_address("".into());
        }
        let changed = next.server(OFFICIAL) != app.config.server(OFFICIAL);
        let result = app.store(next);
        if changed && result.is_ok() {
            actions::clear_account(&ui);
            ui.set_connection("Untested".into());
        }
        report(&ui, result, "Settings saved.");
        refresh(&ui, &app);
    });
    let w = ui.as_weak();
    ui.on_system_changed(move || {
        let ui = w.unwrap();
        if ui.get_mode() == 2 {
            paint(&ui, &theme::palette(ui.get_system_light()));
        }
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_appearance(move |index| {
        let ui = w.unwrap();
        let Some(&mode) = MODES.get(index as usize) else {
            return;
        };
        let mut app = s.borrow_mut();
        if mode == Mode::Custom {
            app.draft = app
                .config
                .appearance
                .themes
                .get(&app.config.appearance.selected)
                .cloned()
                .unwrap_or_else(|| theme::palette(false));
            ui.set_values(model(&app.draft));
            ui.set_theme_name(app.config.appearance.selected.as_str().into());
            ui.set_status("Edit a palette, then save it by name.".into());
        } else {
            let mut c = app.config.clone();
            c.appearance.mode = mode;
            report(&ui, app.store(c), "Theme saved.");
        }
        ui.set_mode(index);
        paint(&ui, &palette_for(&ui, mode, &app.draft));
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_edit(move |idx, value| {
        let ui = w.unwrap();
        let mut app = s.borrow_mut();
        if let Some(slot) = app.draft.get_mut(idx as usize) {
            *slot = value.to_string();
        }
        let valid = theme::validate(&app.draft);
        if valid.is_ok() {
            paint(&ui, &app.draft);
        }
        report(
            &ui,
            valid,
            "Preview · save your theme to keep these colors.",
        );
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_reset(move |idx| {
        let ui = w.unwrap();
        let mut app = s.borrow_mut();
        let i = idx as usize;
        if i >= 7 {
            return;
        }
        app.draft[i] = theme::palette(false)[i].clone();
        ui.set_values(model(&app.draft));
        let valid = theme::validate(&app.draft);
        if valid.is_ok() {
            paint(&ui, &app.draft);
        }
        report(&ui, valid, "Color restored. Save to keep this change.");
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_save_theme(move |name| {
        let ui = w.unwrap();
        let mut app = s.borrow_mut();
        let mut c = app.config.clone();
        let name = name.trim().to_owned();
        c.appearance.themes.insert(name.clone(), app.draft.clone());
        c.appearance.mode = Mode::Custom;
        c.appearance.selected = name;
        report(&ui, app.store(c), "Custom theme saved.");
        refresh(&ui, &app);
    });
    let w = ui.as_weak();
    let s = state.clone();
    ui.on_load_theme(move |name| {
        let ui = w.unwrap();
        let mut app = s.borrow_mut();
        let mut c = app.config.clone();
        if let Some(colors) = c.appearance.themes.get(name.as_str()) {
            app.draft = colors.clone();
            paint(&ui, &app.draft);
            ui.set_values(model(&app.draft));
            ui.set_theme_name(name.clone());
            c.appearance.selected = name.to_string();
            c.appearance.mode = Mode::Custom;
            report(&ui, app.store(c), "Theme selected.");
        }
    });
    let w = ui.as_weak();
    ui.on_run_check(move |play| {
        let ui = w.unwrap();
        if ui.get_busy() {
            return;
        }
        let c = state.borrow().config.clone();
        let ns = match c.server(OFFICIAL) {
            Ok(ns) => ns,
            Err(e) => {
                ui.set_status(e.into());
                return;
            }
        };
        ui.set_busy(true);
        ui.set_status(
            if play {
                "Checking server, patch and local game files…"
            } else {
                "Contacting discovery server… "
            }
            .into(),
        );
        let weak = ui.as_weak();
        std::thread::spawn(move || {
            let mut software = None;
            let reach = server::diagnostics(&ns, &mut software);
            let online = reach.is_ok();
            let result = reach.and_then(|m| {
                if play {
                    game::launch(&c, &ns, &m)
                } else {
                    Ok(())
                }
            });
            let _ = weak.upgrade_in_event_loop(move |ui| {
                let label = if online {
                    match software {
                        Some(v) => format!("KromaRec {v} · 20230414 supported"),
                        None => "Online · 20230414 supported".to_owned(),
                    }
                } else {
                    "Connection check failed".to_owned()
                };
                ui.set_connection(label.into());
                let exit = play && c.exit_after_launch && result.is_ok();
                ui.set_busy(false);
                report(
                    &ui,
                    result,
                    if play {
                        "Launch request sent to Steam."
                    } else {
                        "Connected · server accepts build 20230414."
                    },
                );
                if exit {
                    let _ = ui.hide();
                }
            });
        });
    });
}
