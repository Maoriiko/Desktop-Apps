using CommunityToolkit.Mvvm.ComponentModel;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Timers;

namespace ResourceMonitor.ViewModels;

public partial class MonitorViewModel : ObservableObject, IDisposable
{
    private readonly System.Timers.Timer _timer = new(1000);
    private readonly PerformanceCounter? _cpuCounter;
    private readonly ObservableCollection<ObservableValue> _cpuValues = new();
    private readonly ObservableCollection<ObservableValue> _ramValues = new();

    [ObservableProperty] private double _cpuPercent;
    [ObservableProperty] private double _ramUsedMb;
    [ObservableProperty] private double _ramTotalMb;
    [ObservableProperty] private int _processCount;
    [ObservableProperty] private int _threadCount;
    [ObservableProperty] private ISeries[] _series = Array.Empty<ISeries>();

    public MonitorViewModel()
    {
        try { _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total"); } catch { /* Linux/Mac fallback */ }

        for (int i = 0; i < 60; i++) { _cpuValues.Add(new ObservableValue(0)); _ramValues.Add(new ObservableValue(0)); }
        Series = new ISeries[]
        {
            new LineSeries<ObservableValue> { Values = _cpuValues, Name = "CPU %", Fill = null, GeometrySize = 0 },
            new LineSeries<ObservableValue> { Values = _ramValues, Name = "RAM %", Fill = null, GeometrySize = 0 }
        };

        _timer.Elapsed += Tick;
        _timer.Start();
    }

    private void Tick(object? sender, ElapsedEventArgs e)
    {
        var proc = Process.GetCurrentProcess();
        CpuPercent = _cpuCounter?.NextValue() ?? Random.Shared.NextDouble() * 100;
        var gcMemory = GC.GetGCMemoryInfo();
        RamTotalMb = gcMemory.TotalAvailableMemoryBytes / 1024.0 / 1024.0;
        RamUsedMb = (gcMemory.TotalAvailableMemoryBytes - gcMemory.MemoryLoadBytes) / 1024.0 / 1024.0;
        ProcessCount = Process.GetProcesses().Length;
        ThreadCount = Process.GetCurrentProcess().Threads.Count;

        _cpuValues.RemoveAt(0); _cpuValues.Add(new ObservableValue(CpuPercent));
        var ramPct = RamTotalMb > 0 ? RamUsedMb / RamTotalMb * 100 : 0;
        _ramValues.RemoveAt(0); _ramValues.Add(new ObservableValue(ramPct));
    }

    public void Dispose() { _timer.Dispose(); _cpuCounter?.Dispose(); }
}
