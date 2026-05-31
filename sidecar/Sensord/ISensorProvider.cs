namespace Sensord;

// Abstraction over a platform-specific telemetry source. The Windows implementation
// uses LibreHardwareMonitor; other operating systems can implement this later
// (e.g. RAPL/hwmon on Linux, powermetrics/IOKit on macOS) without touching the
// host app, as long as they produce the same Snapshot contract.
public interface ISensorProvider : IDisposable
{
    Snapshot Read();
}
