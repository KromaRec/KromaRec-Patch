use serde::{Deserialize, Serialize};
use std::collections::BTreeMap;
pub const ROLES: [&str; 7] = [
    "Background",
    "Surface",
    "Accent",
    "Text",
    "Secondary text",
    "Button",
    "Border",
];
pub type Colors = [String; 7];

pub fn palette(light: bool) -> Colors {
    if light {
        [
            "#FBF8FC", "#F0EAF4", "#603477", "#241E2B", "#55485D", "#9FE8E8", "#85758B",
        ]
    } else {
        [
            "#191520", "#292332", "#E39EF1", "#FEFEFE", "#D7C9DE", "#7DE2FF", "#897996",
        ]
    }
    .map(str::to_owned)
}
#[derive(Debug, Default, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Mode {
    #[default]
    Dark,
    Light,
    System,
    Custom,
}
#[derive(Debug, Default, Clone, Serialize, Deserialize)]
#[serde(default)]
pub struct Appearance {
    pub mode: Mode,
    pub selected: String,
    pub themes: BTreeMap<String, Colors>,
}

pub fn rgb(hex: &str) -> Result<[u8; 3], String> {
    if hex.len() != 7 || !hex.starts_with('#') || !hex[1..].bytes().all(|c| c.is_ascii_hexdigit()) {
        return Err("Use six hexadecimal digits, for example #7DE2FF.".into());
    }
    Ok([1, 3, 5].map(|i| u8::from_str_radix(&hex[i..i + 2], 16).unwrap()))
}
fn luminance([r, g, b]: [u8; 3]) -> f64 {
    let [r, g, b] = [r, g, b].map(|v| {
        let x = f64::from(v) / 255.;
        if x <= 0.04045 {
            x / 12.92
        } else {
            ((x + 0.055) / 1.055).powf(2.4)
        }
    });
    0.2126 * r + 0.7152 * g + 0.0722 * b
}
pub fn ink(hex: &str) -> &'static str {
    if luminance(rgb(hex).unwrap()) > 0.179 {
        "#000000"
    } else {
        "#FFFFFF"
    }
}
pub fn validate(colors: &Colors) -> Result<(), String> {
    let mut l = [0.; 7];
    for (i, c) in colors.iter().enumerate() {
        l[i] = luminance(rgb(c)?);
    }
    for i in [2, 3, 4, 6] {
        for j in [0, 1] {
            if (l[i].max(l[j]) + 0.05) / (l[i].min(l[j]) + 0.05) < (if i == 6 { 3.0 } else { 4.5 })
            {
                return Err(format!(
                    "{} needs more contrast against {}.",
                    ROLES[i], ROLES[j]
                ));
            }
        }
    }
    Ok(())
}
