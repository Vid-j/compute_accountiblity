using LibreHardwareMonitor.Hardware;

namespace Sensord;

// Standard LibreHardwareMonitor visitor that forces every hardware node (and its
// sub-hardware) to refresh its sensor values when the computer tree is traversed.
internal sealed class UpdateVisitor : IVisitor
{
    public void VisitComputer(IComputer computer) => computer.Traverse(this);

    public void VisitHardware(IHardware hardware)
    {
        hardware.Update();
        foreach (IHardware sub in hardware.SubHardware)
            sub.Accept(this);
    }

    public void VisitSensor(ISensor sensor) { }

    public void VisitParameter(IParameter parameter) { }
}
