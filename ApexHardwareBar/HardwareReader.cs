using LibreHardwareMonitor.Hardware;

namespace ApexHardwareBar;

public sealed class HardwareSnapshot
{
    public float? CpuTemp { get; init; }
    public float? GpuTemp { get; init; }
    public float? SsdTemp { get; init; }
    public float? CpuLoad { get; init; }
    public float? GpuLoad { get; init; }
    public double RamUsedGb { get; init; }
    public double RamTotalGb { get; init; }
    public float? GpuMemoryUsedGb { get; init; }
}

public sealed class HardwareReader : IDisposable
{
    private readonly Computer _computer = new()
    {
        IsCpuEnabled = true,
        IsGpuEnabled = true,
        IsStorageEnabled = true,
        IsMemoryEnabled = true,
        IsMotherboardEnabled = true
    };

    public HardwareReader()
    {
        _computer.Open();
    }

    public HardwareSnapshot Read()
    {
        foreach (var hardware in _computer.Hardware)
            UpdateRecursive(hardware);

        var all = Flatten(_computer.Hardware).ToList();

        float? cpuTemp = FindTemperature(all.Where(h => h.HardwareType == HardwareType.Cpu)
            .SelectMany(h => h.Sensors), "tctl", "tdie", "package", "cpu");
        float? gpuTemp = FindTemperature(all.Where(h => h.HardwareType == HardwareType.GpuAmd ||
                                                         h.HardwareType == HardwareType.GpuNvidia ||
                                                         h.HardwareType == HardwareType.GpuIntel)
            .SelectMany(h => h.Sensors), "core", "gpu");
        float? ssdTemp = FindTemperature(all.Where(h => h.HardwareType == HardwareType.Storage)
            .SelectMany(h => h.Sensors), "composite", "temperature");

        float? cpuLoad = FindLoad(all.Where(h => h.HardwareType == HardwareType.Cpu)
            .SelectMany(h => h.Sensors));
        var gpuSensors = all.Where(h => h.HardwareType == HardwareType.GpuAmd ||
                                         h.HardwareType == HardwareType.GpuNvidia ||
                                         h.HardwareType == HardwareType.GpuIntel)
            .SelectMany(h => h.Sensors).ToList();
        float? gpuLoad = FindLoad(gpuSensors);
        float? vram = gpuSensors.FirstOrDefault(s =>
            s.SensorType == SensorType.SmallData &&
            s.Name.Contains("memory", StringComparison.OrdinalIgnoreCase))?.Value;

        var (used, total) = MemoryStatus();
        return new HardwareSnapshot
        {
            CpuTemp = cpuTemp, GpuTemp = gpuTemp, SsdTemp = ssdTemp,
            CpuLoad = cpuLoad, GpuLoad = gpuLoad,
            RamUsedGb = used, RamTotalGb = total,
            GpuMemoryUsedGb = vram.HasValue ? vram.Value / 1024f : null
        };
    }

    private static void UpdateRecursive(IHardware hardware)
    {
        hardware.Update();
        foreach (var sub in hardware.SubHardware)
            UpdateRecursive(sub);
    }

    private static IEnumerable<IHardware> Flatten(IEnumerable<IHardware> items)
    {
        foreach (var item in items)
        {
            yield return item;
            foreach (var child in Flatten(item.SubHardware))
                yield return child;
        }
    }

    private static float? FindTemperature(IEnumerable<ISensor> sensors, params string[] preferred)
    {
        var matches = sensors.Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue).ToList();
        if (matches.Count == 0) return null;
        foreach (var term in preferred)
        {
            var match = matches.FirstOrDefault(s => s.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            if (match?.Value is float value) return value;
        }
        return matches.First().Value;
    }

    private static float? FindLoad(IEnumerable<ISensor> sensors)
    {
        var matches = sensors.Where(s => s.SensorType == SensorType.Load && s.Value.HasValue).ToList();
        var preferred = matches.FirstOrDefault(s =>
            s.Name.Contains("total", StringComparison.OrdinalIgnoreCase) ||
            s.Name.Contains("core", StringComparison.OrdinalIgnoreCase) ||
            s.Name.Contains("3d", StringComparison.OrdinalIgnoreCase));
        return (preferred ?? matches.FirstOrDefault())?.Value;
    }

    private static (double Used, double Total) MemoryStatus()
    {
        var m = new MEMORYSTATUSEX();
        m.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<MEMORYSTATUSEX>();
        if (!GlobalMemoryStatusEx(ref m)) return (0, 0);
        const double gb = 1024d * 1024d * 1024d;
        return ((m.ullTotalPhys - m.ullAvailPhys) / gb, m.ullTotalPhys / gb);
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile,
                     ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    public void Dispose() => _computer.Close();
}
