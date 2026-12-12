pub const FILES: &[(&str, &[u8])] = &[
    ("Integration/StartupFrames.cs", include_bytes!("../../Integration/StartupFrames.cs")),
    ("Plugin.cs", include_bytes!("../../Plugin.cs")),
    (
        "KromaRec-Patch.csproj",
        include_bytes!("../../KromaRec-Patch.csproj"),
    ),
    ("global.json", include_bytes!("../../global.json")),
    (
        "Integration/AuthFactory.cs",
        include_bytes!("../../Integration/AuthFactory.cs"),
    ),
    (
        "Integration/ClientSettings.cs",
        include_bytes!("../../Integration/ClientSettings.cs"),
    ),
    (
        "Integration/PhotonBindings.cs",
        include_bytes!("../../Integration/PhotonBindings.cs"),
    ),
    (
        "Integration/PhotonTicketCache.cs",
        include_bytes!("../../Integration/PhotonTicketCache.cs"),
    ),
    (
        "Integration/StartupTrace.cs",
        include_bytes!("../../Integration/StartupTrace.cs"),
    ),
    (
        "Patches/PhotonPatches.cs",
        include_bytes!("../../Patches/PhotonPatches.cs"),
    ),
    (
        "Patches/SendRequestPatch.cs",
        include_bytes!("../../Patches/SendRequestPatch.cs"),
    ),
    (
        "Patches/TicketAuth.cs",
        include_bytes!("../../Patches/TicketAuth.cs"),
    ),
    (
        "Patches/UnityTelemetryPatch.cs",
        include_bytes!("../../Patches/UnityTelemetryPatch.cs"),
    ),
];
