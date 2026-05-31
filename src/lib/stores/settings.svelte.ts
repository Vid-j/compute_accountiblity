import { load, type Store } from "@tauri-apps/plugin-store";

// Defaults: a middle-of-the-road residential electricity price and a typical
// grid carbon intensity. Users adjust these in the settings panel.
const DEFAULT_RATE = 0.16; // USD per kWh
const DEFAULT_CARBON = 400; // gCO2 per kWh

const STORE_FILE = "settings.json";
const KEY_RATE = "electricityRate";
const KEY_CARBON = "carbonIntensity";

class SettingsState {
  rate = $state(DEFAULT_RATE);
  carbon = $state(DEFAULT_CARBON);
  loaded = $state(false);

  private store: Store | null = null;

  async init(): Promise<void> {
    if (this.loaded) return;
    try {
      this.store = await load(STORE_FILE, { autoSave: true, defaults: {} });
      const rate = await this.store.get<number>(KEY_RATE);
      const carbon = await this.store.get<number>(KEY_CARBON);
      if (typeof rate === "number" && rate >= 0) this.rate = rate;
      if (typeof carbon === "number" && carbon >= 0) this.carbon = carbon;
    } catch (err) {
      console.error("Failed to load settings store:", err);
    } finally {
      this.loaded = true;
    }
  }

  async setRate(value: number): Promise<void> {
    if (!Number.isFinite(value) || value < 0) return;
    this.rate = value;
    await this.store?.set(KEY_RATE, value);
  }

  async setCarbon(value: number): Promise<void> {
    if (!Number.isFinite(value) || value < 0) return;
    this.carbon = value;
    await this.store?.set(KEY_CARBON, value);
  }
}

export const settings = new SettingsState();
