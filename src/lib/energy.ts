// Helpers for converting accumulated energy (kWh) into cost and carbon figures,
// plus small formatting utilities shared across the dashboard.

export function costUsd(kwh: number, ratePerKwh: number): number {
  return kwh * ratePerKwh;
}

// Returns grams of CO2 for the given energy and grid intensity (gCO2/kWh).
export function co2Grams(kwh: number, gramsPerKwh: number): number {
  return kwh * gramsPerKwh;
}

export function formatWatts(value: number | null | undefined): string {
  if (value == null || Number.isNaN(value)) return "--";
  return `${value.toFixed(1)} W`;
}

export function formatKwh(kwh: number): string {
  if (kwh < 0.001) return `${(kwh * 1000).toFixed(2)} Wh`;
  return `${kwh.toFixed(4)} kWh`;
}

export function formatUsd(value: number): string {
  return `$${value.toFixed(value < 1 ? 4 : 2)}`;
}

export function formatCo2(grams: number): string {
  if (grams < 1000) return `${grams.toFixed(1)} g`;
  return `${(grams / 1000).toFixed(3)} kg`;
}

export function formatDuration(ms: number): string {
  const totalSeconds = Math.max(0, Math.floor(ms / 1000));
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  const pad = (n: number) => n.toString().padStart(2, "0");
  return `${pad(hours)}:${pad(minutes)}:${pad(seconds)}`;
}
