import { listen } from "@tauri-apps/api/event";

// Mirror of the JSON contract emitted by the C# sidecar (see sidecar/Sensord/Contract.cs).
export interface Reading {
  watts: number | null;
  load: number | null;
  estimated: boolean;
}

export interface SystemReading {
  watts: number | null;
  estimated: boolean;
}

export interface HostInfo {
  os: string;
  cpuName: string;
  gpuName: string;
}

export interface Snapshot {
  v: number;
  ts: number;
  cpu: Reading;
  gpu: Reading;
  system: SystemReading;
  host: HostInfo;
}

export interface SensorStatus {
  state: "init" | "starting" | "live" | "stopped" | "error" | string;
  message?: string | null;
  code?: number | null;
}

// How much recent history to keep for the live chart.
const HISTORY_MS = 5 * 60 * 1000;
// Ignore implausible gaps (e.g. machine sleep) when integrating energy.
const MAX_GAP_HOURS = 1;

class SensorState {
  latest = $state<Snapshot | null>(null);
  status = $state<SensorStatus>({ state: "init" });

  // Rolling history for charts (timestamps in seconds for uPlot).
  times = $state<number[]>([]);
  cpuWatts = $state<number[]>([]);
  gpuWatts = $state<number[]>([]);
  systemWatts = $state<number[]>([]);

  // Accumulated energy for the current session (kWh).
  sessionKwh = $state(0);
  cpuKwh = $state(0);
  gpuKwh = $state(0);
  sessionStart = $state<number | null>(null);

  private lastTs: number | null = null;

  ingest(snapshot: Snapshot): void {
    this.latest = snapshot;
    if (this.status.state !== "live") {
      this.status = { state: "live" };
    }
    if (this.sessionStart === null) {
      this.sessionStart = snapshot.ts;
    }

    // Integrate power over elapsed time: kWh += W * hours / 1000.
    if (this.lastTs !== null) {
      const dtHours = (snapshot.ts - this.lastTs) / 3_600_000;
      if (dtHours > 0 && dtHours < MAX_GAP_HOURS) {
        this.sessionKwh += ((snapshot.system.watts ?? 0) * dtHours) / 1000;
        this.cpuKwh += ((snapshot.cpu.watts ?? 0) * dtHours) / 1000;
        this.gpuKwh += ((snapshot.gpu.watts ?? 0) * dtHours) / 1000;
      }
    }
    this.lastTs = snapshot.ts;

    this.times.push(snapshot.ts / 1000);
    this.cpuWatts.push(snapshot.cpu.watts ?? 0);
    this.gpuWatts.push(snapshot.gpu.watts ?? 0);
    this.systemWatts.push(snapshot.system.watts ?? 0);

    const cutoff = (snapshot.ts - HISTORY_MS) / 1000;
    while (this.times.length > 1 && this.times[0] < cutoff) {
      this.times.shift();
      this.cpuWatts.shift();
      this.gpuWatts.shift();
      this.systemWatts.shift();
    }
  }

  resetSession(): void {
    this.sessionKwh = 0;
    this.cpuKwh = 0;
    this.gpuKwh = 0;
    this.sessionStart = this.latest?.ts ?? Date.now();
    this.lastTs = this.latest?.ts ?? null;
  }
}

export const sensor = new SensorState();

let listenersStarted = false;

// Subscribe to the Rust-side event bridge. Safe to call multiple times.
export async function initSensorListeners(): Promise<void> {
  if (listenersStarted) return;
  listenersStarted = true;

  await listen<Snapshot>("sensor-tick", (event) => {
    sensor.ingest(event.payload);
  });

  await listen<SensorStatus>("sensor-status", (event) => {
    // Don't let a benign status overwrite the "live" state once data flows.
    if (sensor.status.state === "live" && event.payload.state === "starting") {
      return;
    }
    sensor.status = event.payload;
  });
}
