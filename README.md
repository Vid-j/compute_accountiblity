# Compute Accountability

A lightweight desktop app that tracks your computer's **real-time power draw** and
**energy footprint** (kWh, cost, and CO2). Built to be eco-friendly itself: a tiny
Tauri shell instead of Electron, with hardware polling done by a minimal native
sidecar.

## Architecture

```
C# sidecar (sensord)            Tauri (Rust core)              Svelte UI
LibreHardwareMonitor  --JSON--> shell plugin reads stdout  --> sensor store
1 Hz stdout stream              emits "sensor-tick" event       gauges + uPlot chart
                                                                kWh / cost / CO2
```

- **`sidecar/Sensord`** - C# / .NET console app using
  [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
  to poll CPU, GPU, and system power once per second and print one JSON line per
  tick to stdout. Implements an `ISensorProvider` abstraction so non-Windows
  backends can be added later behind the same JSON contract.
- **`src-tauri`** - Rust core. On startup it spawns the sidecar via the Tauri shell
  plugin, streams its stdout, and forwards each reading to the frontend as a
  `sensor-tick` event. Lifecycle is tied to the app window.
- **`src`** - SvelteKit (static SPA) frontend: live gauges, a 5-minute uPlot power
  chart, and session energy/cost/CO2 tiles. Electricity rate and grid carbon
  intensity are configurable and persisted via the Tauri store plugin.

## Prerequisites

- [Node.js](https://nodejs.org/) (LTS) and npm
- [Rust](https://www.rust-lang.org/tools/install) (stable, MSVC toolchain on Windows)
- [.NET SDK 10](https://dotnet.microsoft.com/) (for the sidecar)
- Windows with the Visual Studio C++ build tools (for the Tauri/MSVC linker)

## Develop

```bash
npm install
npm run tauri dev
```

`tauri dev` automatically builds the C# sidecar first (via
`scripts/build-sidecar.ps1`) and copies it into `src-tauri/binaries/` with the
target-triple name Tauri expects.

## Build

```bash
npm run tauri build
```

## Power accuracy & permissions

True hardware wattage requires administrator privileges (LibreHardwareMonitor reads
package power via a kernel driver). The app runs fine **without** elevation but
falls back to load-based **estimates** for any sensor it can't read directly; these
values are flagged `est.` in the UI. For accurate readings, launch via
**Run as administrator**.

Cost and CO2 are estimates derived from the kWh you accumulate and the electricity
rate / grid carbon intensity set in the Settings panel.
