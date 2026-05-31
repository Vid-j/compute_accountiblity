use std::sync::Mutex;

use tauri::{Emitter, Manager};
use tauri_plugin_shell::process::{CommandChild, CommandEvent};
use tauri_plugin_shell::ShellExt;

// Holds the running sidecar child so it is not dropped (dropping would close its
// stdin pipe and cause the sidecar to exit). We kill it explicitly on window close.
struct SidecarProcess(Mutex<Option<CommandChild>>);

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_opener::init())
        .plugin(tauri_plugin_shell::init())
        .plugin(tauri_plugin_store::Builder::default().build())
        .setup(|app| {
            start_sensor_sidecar(app);
            Ok(())
        })
        .on_window_event(|window, event| {
            if matches!(event, tauri::WindowEvent::Destroyed) {
                if let Some(state) = window.app_handle().try_state::<SidecarProcess>() {
                    if let Ok(mut guard) = state.0.lock() {
                        if let Some(child) = guard.take() {
                            let _ = child.kill();
                        }
                    }
                }
            }
        })
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}

// Spawns the "sensord" sidecar and forwards its stdout JSON lines to the frontend
// as `sensor-tick` events. Lifecycle changes are reported via `sensor-status`.
fn start_sensor_sidecar(app: &tauri::App) {
    let handle = app.handle().clone();

    let command = match handle.shell().sidecar("sensord") {
        Ok(command) => command,
        Err(err) => {
            emit_status(&handle, "error", Some(&err.to_string()));
            return;
        }
    };

    let (mut rx, child) = match command.spawn() {
        Ok(pair) => pair,
        Err(err) => {
            emit_status(&handle, "error", Some(&err.to_string()));
            return;
        }
    };

    app.manage(SidecarProcess(Mutex::new(Some(child))));
    emit_status(&handle, "starting", None);

    let task_handle = handle.clone();
    tauri::async_runtime::spawn(async move {
        while let Some(event) = rx.recv().await {
            match event {
                CommandEvent::Stdout(bytes) => {
                    let text = String::from_utf8_lossy(&bytes);
                    let trimmed = text.trim();
                    if trimmed.is_empty() {
                        continue;
                    }
                    match serde_json::from_str::<serde_json::Value>(trimmed) {
                        Ok(value) => {
                            let _ = task_handle.emit("sensor-tick", value);
                        }
                        Err(err) => {
                            eprintln!("sensord: failed to parse line: {err}");
                        }
                    }
                }
                CommandEvent::Stderr(bytes) => {
                    eprintln!("sensord: {}", String::from_utf8_lossy(&bytes));
                }
                CommandEvent::Terminated(payload) => {
                    let _ = task_handle.emit(
                        "sensor-status",
                        serde_json::json!({ "state": "stopped", "code": payload.code }),
                    );
                    break;
                }
                CommandEvent::Error(err) => {
                    emit_status(&task_handle, "error", Some(&err));
                }
                _ => {}
            }
        }
    });
}

fn emit_status(handle: &tauri::AppHandle, state: &str, message: Option<&str>) {
    let _ = handle.emit(
        "sensor-status",
        serde_json::json!({ "state": state, "message": message }),
    );
}
