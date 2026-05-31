<script lang="ts">
  import { settings } from "$lib/stores/settings.svelte";

  let rateInput = $state(settings.rate.toString());
  let carbonInput = $state(settings.carbon.toString());

  // Keep local inputs in sync once the persisted settings have loaded.
  $effect(() => {
    if (settings.loaded) {
      rateInput = settings.rate.toString();
      carbonInput = settings.carbon.toString();
    }
  });

  async function applyRate() {
    const v = parseFloat(rateInput);
    if (Number.isFinite(v) && v >= 0) await settings.setRate(v);
  }

  async function applyCarbon() {
    const v = parseFloat(carbonInput);
    if (Number.isFinite(v) && v >= 0) await settings.setCarbon(v);
  }
</script>

<section class="settings">
  <h2>Settings</h2>
  <div class="fields">
    <label>
      <span>Electricity rate</span>
      <div class="input-row">
        <span class="prefix">$</span>
        <input
          type="number"
          min="0"
          step="0.01"
          bind:value={rateInput}
          onchange={applyRate}
          onblur={applyRate}
        />
        <span class="suffix">/ kWh</span>
      </div>
    </label>

    <label>
      <span>Grid carbon intensity</span>
      <div class="input-row">
        <input
          type="number"
          min="0"
          step="10"
          bind:value={carbonInput}
          onchange={applyCarbon}
          onblur={applyCarbon}
        />
        <span class="suffix">gCO2 / kWh</span>
      </div>
    </label>
  </div>
  <p class="hint">
    These values drive the cost and CO2 estimates. Find your electricity rate on a recent
    utility bill, and your grid's carbon intensity from your regional energy provider.
  </p>
</section>

<style>
  .settings {
    background: rgba(255, 255, 255, 0.03);
    border: 1px solid rgba(255, 255, 255, 0.06);
    border-radius: 12px;
    padding: 1.2rem 1.4rem;
  }

  h2 {
    margin: 0 0 1rem;
    font-size: 1.05rem;
    color: #e2e8f0;
  }

  .fields {
    display: flex;
    flex-wrap: wrap;
    gap: 1.5rem;
  }

  label {
    display: flex;
    flex-direction: column;
    gap: 0.45rem;
    color: #94a3b8;
    font-size: 0.82rem;
  }

  .input-row {
    display: flex;
    align-items: center;
    gap: 0.4rem;
  }

  input {
    width: 7rem;
    background: rgba(15, 23, 42, 0.6);
    border: 1px solid rgba(148, 163, 184, 0.25);
    border-radius: 8px;
    padding: 0.45rem 0.6rem;
    color: #f1f5f9;
    font-size: 0.95rem;
  }

  input:focus {
    outline: none;
    border-color: #34d399;
  }

  .prefix,
  .suffix {
    color: #cbd5e1;
    font-size: 0.85rem;
  }

  .hint {
    margin: 1rem 0 0;
    color: #64748b;
    font-size: 0.78rem;
    line-height: 1.5;
    max-width: 60ch;
  }
</style>
