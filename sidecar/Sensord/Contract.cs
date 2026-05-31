namespace Sensord;

// Versioned, OS-agnostic data contract emitted as one JSON line per tick on stdout.
// Property names are serialized as camelCase (see Program.cs JsonSerializerOptions),
// so e.g. CpuName -> "cpuName". A future macOS/Linux backend should emit this same shape.

public sealed record Snapshot(
    int V,
    long Ts,
    Reading Cpu,
    Reading Gpu,
    SystemReading System,
    Host Host);

public sealed record Reading(
    double? Watts,
    double? Load,
    bool Estimated);

public sealed record SystemReading(
    double? Watts,
    bool Estimated);

public sealed record Host(
    string Os,
    string CpuName,
    string GpuName);
