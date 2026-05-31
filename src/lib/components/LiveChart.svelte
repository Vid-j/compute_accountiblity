<script lang="ts">
  import uPlot from "uplot";
  import "uplot/dist/uPlot.min.css";
  import { onMount } from "svelte";

  interface SeriesDef {
    label: string;
    color: string;
    data: number[];
  }

  interface Props {
    times: number[];
    series: SeriesDef[];
    height?: number;
  }

  let { times, series, height = 300 }: Props = $props();

  let container: HTMLDivElement;
  let chart: uPlot | null = null;

  const AXIS_STROKE = "#94a3b8";
  const GRID_STROKE = "rgba(148, 163, 184, 0.12)";

  function buildOptions(width: number): uPlot.Options {
    return {
      width,
      height,
      cursor: { y: false },
      legend: { show: true, live: true },
      scales: { x: { time: true }, y: { range: (_u, _min, max) => [0, Math.max(10, max * 1.1)] } },
      axes: [
        {
          stroke: AXIS_STROKE,
          grid: { stroke: GRID_STROKE, width: 1 },
          ticks: { stroke: GRID_STROKE, width: 1 },
        },
        {
          stroke: AXIS_STROKE,
          label: "Watts",
          labelSize: 30,
          grid: { stroke: GRID_STROKE, width: 1 },
          ticks: { stroke: GRID_STROKE, width: 1 },
          values: (_u, vals) => vals.map((v) => `${v} W`),
        },
      ],
      series: [
        {},
        ...series.map((s) => ({
          label: s.label,
          stroke: s.color,
          width: 2,
          points: { show: false },
        })),
      ],
    };
  }

  function buildData(): uPlot.AlignedData {
    return [times, ...series.map((s) => s.data)] as unknown as uPlot.AlignedData;
  }

  onMount(() => {
    chart = new uPlot(buildOptions(container.clientWidth || 800), buildData(), container);

    const observer = new ResizeObserver(() => {
      if (chart) chart.setSize({ width: container.clientWidth, height });
    });
    observer.observe(container);

    return () => {
      observer.disconnect();
      chart?.destroy();
      chart = null;
    };
  });

  $effect(() => {
    // Track mutations of the rolling buffers so the chart refreshes each tick.
    void times.length;
    for (const s of series) void s.data.length;
    if (chart) chart.setData(buildData());
  });
</script>

<div class="chart" bind:this={container}></div>

<style>
  .chart {
    width: 100%;
  }

  :global(.u-legend) {
    color: #cbd5e1;
    font-size: 0.82rem;
  }

  :global(.u-legend .u-marker) {
    width: 10px;
    height: 10px;
  }

  :global(.u-axis) {
    color: #94a3b8;
  }
</style>
