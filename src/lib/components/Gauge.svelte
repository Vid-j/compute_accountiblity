<script lang="ts">
  interface Props {
    label: string;
    value: number | null | undefined;
    max: number;
    unit?: string;
    accent?: string;
    estimated?: boolean;
    sublabel?: string;
  }

  let {
    label,
    value,
    max,
    unit = "W",
    accent = "#34d399",
    estimated = false,
    sublabel = "",
  }: Props = $props();

  const RADIUS = 70;
  const STROKE = 12;
  // 270-degree arc (gauge style), starting bottom-left.
  const ARC_DEGREES = 270;
  const circumference = 2 * Math.PI * RADIUS;
  const arcLength = (ARC_DEGREES / 360) * circumference;

  let safeValue = $derived(value == null || Number.isNaN(value) ? 0 : value);
  let fraction = $derived(Math.max(0, Math.min(1, max > 0 ? safeValue / max : 0)));
  let dash = $derived(`${fraction * arcLength} ${circumference}`);
  let display = $derived(value == null || Number.isNaN(value) ? "--" : safeValue.toFixed(1));
</script>

<div class="gauge">
  <svg viewBox="0 0 180 180" role="img" aria-label={`${label}: ${display} ${unit}`}>
    <g transform="rotate(135 90 90)">
      <circle
        class="track"
        cx="90"
        cy="90"
        r={RADIUS}
        stroke-width={STROKE}
        stroke-dasharray={`${arcLength} ${circumference}`}
        fill="none"
      />
      <circle
        class="value"
        cx="90"
        cy="90"
        r={RADIUS}
        stroke-width={STROKE}
        stroke-dasharray={dash}
        stroke={accent}
        fill="none"
        stroke-linecap="round"
      />
    </g>
    <text x="90" y="86" class="reading" text-anchor="middle">{display}</text>
    <text x="90" y="108" class="unit" text-anchor="middle">{unit}</text>
  </svg>
  <div class="caption">
    <span class="label">{label}</span>
    {#if estimated}
      <span class="badge" title="No hardware power sensor available; value estimated from load.">est.</span>
    {/if}
  </div>
  {#if sublabel}
    <div class="sublabel" title={sublabel}>{sublabel}</div>
  {/if}
</div>

<style>
  .gauge {
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: 0.25rem;
  }

  svg {
    width: 150px;
    height: 150px;
  }

  .track {
    stroke: rgba(255, 255, 255, 0.08);
  }

  .value {
    transition: stroke-dasharray 0.4s ease;
  }

  .reading {
    fill: #f1f5f9;
    font-size: 2rem;
    font-weight: 700;
  }

  .unit {
    fill: #94a3b8;
    font-size: 0.95rem;
    font-weight: 500;
  }

  .caption {
    display: flex;
    align-items: center;
    gap: 0.4rem;
  }

  .label {
    color: #cbd5e1;
    font-weight: 600;
    letter-spacing: 0.02em;
  }

  .badge {
    font-size: 0.65rem;
    text-transform: uppercase;
    color: #fbbf24;
    border: 1px solid rgba(251, 191, 36, 0.5);
    border-radius: 6px;
    padding: 0 0.3rem;
    letter-spacing: 0.05em;
  }

  .sublabel {
    color: #64748b;
    font-size: 0.72rem;
    max-width: 160px;
    text-align: center;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
</style>
