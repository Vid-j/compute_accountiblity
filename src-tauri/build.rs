fn main() {
    // Embed a custom Windows manifest that requests administrator privileges so the
    // hardware sensor sidecar can read all power sensors. On other platforms this is
    // a no-op and the default tauri-build behavior is used.
    let attributes = tauri_build::Attributes::new().windows_attributes(
        tauri_build::WindowsAttributes::new().app_manifest(include_str!("app.manifest")),
    );

    tauri_build::try_build(attributes).expect("failed to run tauri-build");
}
