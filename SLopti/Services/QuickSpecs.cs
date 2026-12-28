namespace SLopti.Services;

using SLopti.Core;
using System.Management;

/// <summary>Быстрое получение характеристик CPU/ОЗУ для генератора параметров запуска.</summary>
public static class QuickSpecs
{
    public static (int cores, int threads, double ramGb) Get()
    {
        int cores = 0;
        int threads = Environment.ProcessorCount;
        try
        {
            using var s = new ManagementObjectSearcher("SELECT NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor");
            foreach (ManagementObject o in s.Get())
            {
                cores += Convert.ToInt32(o["NumberOfCores"] ?? 0);
                threads = Math.Max(threads, Convert.ToInt32(o["NumberOfLogicalProcessors"] ?? 0));
                break;
            }
        }
        catch { }
        if (cores <= 0) cores = Math.Max(1, threads / 2);
        double ramGb = NativeMethods.GetTotalPhysicalMemory() / 1024.0 / 1024.0 / 1024.0;
        if (ramGb <= 0) ramGb = 16;
        return (cores, threads, Math.Round(ramGb));
    }
}
