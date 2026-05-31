<script lang="ts">
  interface Props {
    label: string;
    value: string;
    sublabel?: string;
    accent?: string;
  }

  let { label, value, sublabel = "", accent = "#34d399" }: Props = $props();
</script>

<div class="tile" style={`--accent:${accent}`}>
  <span class="label">{label}</span>
  <span class="value">{value}</span>
  {#if sublabel}
    <span class="sublabel">{sublabel}</span>
  {/if}
</div>

<style>
  .tile {
    background: rgba(255, 255, 255, 0.03);
    border: 1px solid rgba(255, 255, 255, 0.06);
    border-left: 3px solid var(--accent);
    border-radius: 12px;
    padding: 1rem 1.2rem;
    display: flex;
    flex-direction: column;
    gap: 0.3rem;
    min-width: 0;
  }

  .label {
    color: #94a3b8;
    font-size: 0.78rem;
    text-transform: uppercase;
    letter-spacing: 0.06em;
  }

  .value {
    color: #f1f5f9;
    font-size: 1.6rem;
    font-weight: 700;
    line-height: 1.1;
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .sublabel {
    color: #64748b;
    font-size: 0.75rem;
  }
</style>
