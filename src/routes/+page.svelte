<script lang="ts">
  import { onMount } from "svelte";
  import { sensor, initSensorListeners } from "$lib/stores/sensor.svelte";
  import { settings } from "$lib/stores/settings.svelte";
  import {
    costUsd,
    co2Grams,
    formatKwh,
    formatUsd,
    formatCo2,
    formatDuration,
  } from "$lib/energy";
  import Gauge from "$lib/components/Gauge.svelte";
  import LiveChart from "$lib/components/LiveChart.svelte";
  import SummaryTile from "$lib/components/SummaryTile.svelte";
  import SettingsPanel from "$lib/components/SettingsPanel.svelte";

  const CPU_COLOR = "#34d399";
  const GPU_COLOR = "#60a5fa";
  const SYSTEM_COLOR = "#fbbf24";

  let now = $state(Date.now());

  onMount(() => {
    void settings.init();
    void initSensorListeners();
    const timer = setInterval(() => (now = Date.now()), 1000);
    return () => clearInterval(timer);
  });

  // Dynamic gauge ranges so the needle stays meaningful on both low- and high-power rigs.
  function gaugeMax(series: number[], floor: number): number {
    let peak = floor;
    for (const v of series) if (v > peak) peak = v;
    return Math.ceil((peak * 1.25) / 10) * 10;
  }

  let cpu = $derived(sensor.latest?.cpu);
  let gpu = $derived(sensor.latest?.gpu);
  let system = $derived(sensor.latest?.system);
  let host = $derived(sensor.latest?.host);

  let cpuMax = $derived(gaugeMax(sensor.cpuWatts, 65));
  let gpuMax = $derived(gaugeMax(sensor.gpuWatts, 150));
  let systemMax = $derived(gaugeMax(sensor.systemWatts, 200));

  let cost = $derived(costUsd(sensor.sessionKwh, settings.rate));
  let co2 = $derived(co2Grams(sensor.sessionKwh, settings.carbon));

  let elapsedMs = $derived(sensor.sessionStart ? now - sensor.sessionStart : 0);

  let chartSeries = $derived([
    { label: "CPU", color: CPU_COLOR, data: sensor.cpuWatts },
    { label: "GPU", color: GPU_COLOR, data: sensor.gpuWatts },
    { label: "System", color: SYSTEM_COLOR, data: sensor.systemWatts },
  ]);

  let statusLabel = $derived(
    sensor.status.state === "live"
      ? "Live"
      : sensor.status.state === "starting"
        ? "Starting sensor..."
        : sensor.status.state === "stopped"
          ? "Sensor stopped"
          : sensor.status.state === "error"
            ? "Sensor error"
            : "Waiting for sensor...",
  );

  let statusOk = $derived(sensor.status.state === "live");
</script>

<main>
  <header>
    <div class="title-block">
      <h1>Compute Accountability</h1>
      <p class="subtitle">Real-time power &amp; energy footprint</p>
    </div>
    <div class="status" class:ok={statusOk}>
      <span class="dot"></span>
      <span>{statusLabel}</span>
    </div>
  </header>

  {#if host}
    <p class="hostline">
      {host.cpuName} &middot; {host.gpuName}
    </p>
  {/if}

  {#if sensor.status.state === "error"}
    <div class="alert">
      Could not start the hardware sensor.
      {#if sensor.status.message}<span class="mono">{sensor.status.message}</span>{/if}
      Try launching the app as administrator for full sensor access.
    </div>
  {/if}

  <section class="gauges">
    <Gauge label="CPU" value={cpu?.watts} max={cpuMax} accent={CPU_COLOR} estimated={cpu?.estimated ?? false} sublabel={host?.cpuName ?? ""} />
    <Gauge label="GPU" value={gpu?.watts} max={gpuMax} accent={GPU_COLOR} estimated={gpu?.estimated ?? false} sublabel={host?.gpuName ?? ""} />
    <Gauge label="System" value={system?.watts} max={systemMax} accent={SYSTEM_COLOR} estimated={system?.estimated ?? false} sublabel="Estimated total draw" />
  </section>

  <section class="card">
    <div class="card-head">
      <h2>Power over time</h2>
      <span class="muted">last 5 minutes</span>
    </div>
    {#if sensor.times.length > 1}
      <LiveChart times={sensor.times} series={chartSeries} />
    {:else}
      <div class="placeholder">Collecting samples...</div>
    {/if}
  </section>

  <section class="summary-head">
    <h2>This session</h2>
    <button class="reset" onclick={() => sensor.resetSession()}>Reset</button>
  </section>

  <section class="tiles">
    <SummaryTile label="Duration" value={formatDuration(elapsedMs)} accent="#a78bfa" />
    <SummaryTile label="Energy used" value={formatKwh(sensor.sessionKwh)} sublabel={`CPU ${formatKwh(sensor.cpuKwh)} · GPU ${formatKwh(sensor.gpuKwh)}`} accent={SYSTEM_COLOR} />
    <SummaryTile label="Estimated cost" value={formatUsd(cost)} sublabel={`@ ${formatUsd(settings.rate)}/kWh`} accent="#34d399" />
    <SummaryTile label="Carbon footprint" value={formatCo2(co2)} sublabel={`@ ${settings.carbon} gCO2/kWh`} accent="#f87171" />
  </section>

  <SettingsPanel />

  <footer>
    Power values marked <span class="badge">est.</span> are approximated from utilization when no hardware
    power sensor is available. Cost and CO2 are estimates based on your settings.
  </footer>
</main>

<style>
  main {
    max-width: 1040px;
    margin: 0 auto;
    padding: 2rem 1.75rem 3rem;
    display: flex;
    flex-direction: column;
    gap: 1.5rem;
  }

  header {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    gap: 1rem;
  }

  h1 {
    margin: 0;
    font-size: 1.7rem;
    font-weight: 800;
    letter-spacing: -0.01em;
  }

  .subtitle {
    margin: 0.2rem 0 0;
    color: #94a3b8;
    font-size: 0.9rem;
  }

  .hostline {
    margin: -0.75rem 0 0;
    color: #64748b;
    font-size: 0.82rem;
  }

  .status {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    background: rgba(248, 113, 113, 0.12);
    border: 1px solid rgba(248, 113, 113, 0.4);
    color: #fca5a5;
    border-radius: 999px;
    padding: 0.35rem 0.85rem;
    font-size: 0.82rem;
    white-space: nowrap;
  }

  .status.ok {
    background: rgba(52, 211, 153, 0.12);
    border-color: rgba(52, 211, 153, 0.4);
    color: #6ee7b7;
  }

  .dot {
    width: 8px;
    height: 8px;
    border-radius: 50%;
    background: currentColor;
    box-shadow: 0 0 8px currentColor;
  }

  .alert {
    background: rgba(248, 113, 113, 0.1);
    border: 1px solid rgba(248, 113, 113, 0.35);
    color: #fecaca;
    border-radius: 10px;
    padding: 0.8rem 1rem;
    font-size: 0.85rem;
  }

  .gauges {
    display: grid;
    grid-template-columns: repeat(3, 1fr);
    gap: 1rem;
    background: rgba(255, 255, 255, 0.03);
    border: 1px solid rgba(255, 255, 255, 0.06);
    border-radius: 16px;
    padding: 1.5rem 1rem;
  }

  .card {
    background: rgba(255, 255, 255, 0.03);
    border: 1px solid rgba(255, 255, 255, 0.06);
    border-radius: 16px;
    padding: 1.25rem 1.4rem 1rem;
  }

  .card-head,
  .summary-head {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    margin-bottom: 0.75rem;
  }

  h2 {
    margin: 0;
    font-size: 1.05rem;
    color: #e2e8f0;
  }

  .muted {
    color: #64748b;
    font-size: 0.8rem;
  }

  .placeholder {
    color: #64748b;
    text-align: center;
    padding: 4rem 0;
  }

  .summary-head {
    margin-bottom: -0.5rem;
  }

  .reset {
    background: rgba(255, 255, 255, 0.05);
    border: 1px solid rgba(255, 255, 255, 0.12);
    color: #cbd5e1;
    border-radius: 8px;
    padding: 0.35rem 0.9rem;
    font-size: 0.82rem;
    cursor: pointer;
    transition: border-color 0.2s, background 0.2s;
  }

  .reset:hover {
    border-color: #34d399;
    background: rgba(52, 211, 153, 0.08);
  }

  .tiles {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 1rem;
  }

  footer {
    color: #64748b;
    font-size: 0.76rem;
    line-height: 1.6;
    border-top: 1px solid rgba(255, 255, 255, 0.06);
    padding-top: 1rem;
  }

  .badge {
    color: #fbbf24;
    border: 1px solid rgba(251, 191, 36, 0.5);
    border-radius: 5px;
    padding: 0 0.25rem;
    font-size: 0.7rem;
  }

  .mono {
    font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
    display: block;
    margin: 0.3rem 0;
    color: #fca5a5;
  }

  @media (max-width: 880px) {
    .tiles {
      grid-template-columns: repeat(2, 1fr);
    }
    .gauges {
      grid-template-columns: 1fr;
    }
  }
</style>
