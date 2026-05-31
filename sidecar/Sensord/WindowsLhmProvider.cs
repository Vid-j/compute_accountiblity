using LibreHardwareMonitor.Hardware;

namespace Sensord;

// Windows sensor backend built on LibreHardwareMonitorLib. Full sensor access
// (especially package power and per-rail data) requires the process to run with
// administrator privileges; when a true power sensor is unavailable or reads 0/NaN
// we fall back to a coarse load-based estimate and flag it as estimated.
public sealed class WindowsLhmProvider : ISensorProvider
{
    private readonly Computer _computer;
    private readonly UpdateVisitor _visitor = new();

    private string _cpuName = "Unknown CPU";
    private string _gpuName = "No discrete GPU";

    // Coarse heuristics (watts) used ONLY when no real power sensor is exposed.
    // These are deliberately conservative round numbers, not per-model accurate.
    private const double CpuIdleW = 8.0;
    private const double CpuMaxW = 65.0;
    private const double GpuIdleW = 12.0;
    private const double GpuMaxW = 150.0;

    // Rough allowance for everything not directly measured (RAM, drives, fans,
    // motherboard) plus typical PSU conversion loss.
    private const double SystemBaselineW = 30.0;
    private const double PsuEfficiency = 0.9;

    public WindowsLhmProvider()
    {
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMotherboardEnabled = true,
        };

        _computer.Open();
        _computer.Accept(_visitor);

        foreach (IHardware hw in _computer.Hardware)
        {
            if (hw.HardwareType == HardwareType.Cpu)
                _cpuName = hw.Name;
            else if (IsGpu(hw.HardwareType))
                _gpuName = hw.Name;
        }
    }

    public Snapshot Read()
    {
        _computer.Accept(_visitor);

        (double cpuW, double? cpuLoad, bool cpuReal) = ReadCpu();
        (double gpuW, double? gpuLoad, bool gpuReal) = ReadGpu();

        // System draw is always derived (we cannot read the wall socket), so it is
        // reported as estimated regardless of whether the components were measured.
        double systemW = (cpuW + gpuW + SystemBaselineW) / PsuEfficiency;

        long ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        return new Snapshot(
            V: 1,
            Ts: ts,
            Cpu: new Reading(Round1(cpuW), Round1(cpuLoad), !cpuReal),
            Gpu: new Reading(Round1(gpuW), Round1(gpuLoad), !gpuReal),
            System: new SystemReading(Round1(systemW), true),
            Host: new Host("windows", _cpuName, _gpuName));
    }

    private (double watts, double? load, bool real) ReadCpu()
    {
        foreach (IHardware hw in _computer.Hardware)
        {
            if (hw.HardwareType != HardwareType.Cpu) continue;

            double? power = FindSensor(hw, SensorType.Power, "Package");
            double? load = FindSensor(hw, SensorType.Load, "CPU Total")
                           ?? FindSensor(hw, SensorType.Load, "Total");

            if (IsUsable(power))
                return (power!.Value, load, true);

            return (Estimate(load ?? 0, CpuIdleW, CpuMaxW), load, false);
        }

        return (Estimate(0, CpuIdleW, CpuMaxW), null, false);
    }

    private (double watts, double? load, bool real) ReadGpu()
    {
        foreach (IHardware hw in _computer.Hardware)
        {
            if (!IsGpu(hw.HardwareType)) continue;

            double? power = FindSensor(hw, SensorType.Power, "Package")
                            ?? FindSensor(hw, SensorType.Power, "GPU")
                            ?? FirstSensor(hw, SensorType.Power);
            double? load = FindSensor(hw, SensorType.Load, "GPU Core")
                           ?? FirstSensor(hw, SensorType.Load);

            if (IsUsable(power))
                return (power!.Value, load, true);

            return (Estimate(load ?? 0, GpuIdleW, GpuMaxW), load, false);
        }

        // No GPU detected: report a near-zero estimated draw.
        return (Estimate(0, GpuIdleW, GpuMaxW), null, false);
    }

    private static bool IsGpu(HardwareType type) =>
        type == HardwareType.GpuNvidia ||
        type == HardwareType.GpuAmd ||
        type == HardwareType.GpuIntel;

    private static bool IsUsable(double? value) =>
        value.HasValue && !double.IsNaN(value.Value) && value.Value > 0.0;

    private static double Estimate(double loadPercent, double idleW, double maxW)
    {
        double clamped = Math.Clamp(loadPercent, 0.0, 100.0);
        return idleW + (clamped / 100.0) * (maxW - idleW);
    }

    private static double? FindSensor(IHardware hw, SensorType type, string nameContains)
    {
        foreach (ISensor s in hw.Sensors)
        {
            if (s.SensorType == type &&
                s.Value.HasValue &&
                s.Name.Contains(nameContains, StringComparison.OrdinalIgnoreCase))
                return s.Value.Value;
        }

        foreach (IHardware sub in hw.SubHardware)
        {
            double? r = FindSensor(sub, type, nameContains);
            if (r.HasValue) return r;
        }

        return null;
    }

    private static double? FirstSensor(IHardware hw, SensorType type)
    {
        foreach (ISensor s in hw.Sensors)
        {
            if (s.SensorType == type && s.Value.HasValue)
                return s.Value.Value;
        }

        foreach (IHardware sub in hw.SubHardware)
        {
            double? r = FirstSensor(sub, type);
            if (r.HasValue) return r;
        }

        return null;
    }

    private static double? Round1(double? value) =>
        value.HasValue ? Math.Round(value.Value, 1) : null;

    public void Dispose()
    {
        try { _computer.Close(); }
        catch { /* ignore shutdown errors */ }
    }
}
