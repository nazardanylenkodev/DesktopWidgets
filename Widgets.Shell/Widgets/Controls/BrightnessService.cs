using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Widgets.Shell.Controls;

internal sealed class BrightnessService
{
    private readonly object _ddcLock = new();

    public bool TryGetBrightness(out double normalized)
    {
        normalized = 0.5;

        if (TryGetWmiBrightness(out normalized))
            return true;

        return TryGetDdcBrightness(out normalized);
    }

    public bool TrySetBrightness(double normalized)
    {
        double clamped = Math.Clamp(normalized, 0.0, 1.0);
        int pct = (int)Math.Round(clamped * 100.0);

        // Запускаємо обидва канали: WMI (вбудований екран) і DDC/CI (зовнішні монітори)
        bool wmiOk = TrySetWmiBrightness(pct);
        bool ddcOk = TrySetDdcBrightness(pct);

        return wmiOk || ddcOk;
    }

    // --- 1. Ноутбуки: root/wmi ---
    private static bool TryGetWmiBrightness(out double normalized)
    {
        normalized = 0.5;
        try
        {
            var (output, error, exitCode) = RunPowerShell(
                "$m = Get-CimInstance -Namespace root/wmi -ClassName WmiMonitorBrightness -ErrorAction Stop | Select-Object -First 1; if ($null -eq $m) { exit 1 }; $m.CurrentBrightness");

            if (exitCode == 0 && double.TryParse(output.Trim(), out var pct))
            {
                normalized = Math.Clamp(pct / 100.0, 0.0, 1.0);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(error))
                Debug.WriteLine($"[Brightness][WMI Get] {error.Trim()}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Brightness][WMI Get ex] {ex.Message}");
        }

        return false;
    }

    private static bool TrySetWmiBrightness(int pct)
    {
        try
        {
            var (_, error, exitCode) = RunPowerShell(
                $"$m = Get-CimInstance -Namespace root/wmi -ClassName WmiMonitorBrightnessMethods -ErrorAction Stop | Select-Object -First 1; if ($null -eq $m) {{ exit 1 }}; $m.WmiSetBrightness(1,{pct})");

            if (exitCode == 0)
                return true;

            if (!string.IsNullOrWhiteSpace(error))
                Debug.WriteLine($"[Brightness][WMI Set] {error.Trim()}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Brightness][WMI Set ex] {ex.Message}");
        }

        return false;
    }

    // --- 2. Зовнішні монітори: DDC/CI (dxva2.dll) ---
    private bool TryGetDdcBrightness(out double normalized)
    {
        normalized = 0.5;
        lock (_ddcLock)
        {
            var monitors = EnumeratePhysicalMonitors();
            if (monitors.Count == 0)
                return false;

            try
            {
                foreach (var m in monitors)
                {
                    if (GetMonitorBrightness(m.hPhysicalMonitor, out uint min, out uint cur, out uint max) && max > min)
                    {
                        double ratio = (double)(cur - min) / (max - min);
                        normalized = Math.Clamp(ratio, 0.0, 1.0);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Brightness][DDC Get ex] {ex.Message}");
            }
            finally
            {
                DestroyMonitors(monitors);
            }
        }

        return false;
    }

    private bool TrySetDdcBrightness(int pct)
    {
        lock (_ddcLock)
        {
            var monitors = EnumeratePhysicalMonitors();
            if (monitors.Count == 0)
                return false;

            try
            {
                bool anySuccess = false;

                for (int i = 0; i < monitors.Count; i++)
                {
                    var m = monitors[i];
                    if (!GetMonitorBrightness(m.hPhysicalMonitor, out uint min, out _, out uint max) || max <= min)
                    {
                        Debug.WriteLine($"[Brightness][DDC Set] Monitor[{i}] ({m.szPhysicalMonitorDescription}) does not expose brightness range.");
                        continue;
                    }

                    uint target = min + (uint)Math.Round((max - min) * (pct / 100.0));
                    if (SetMonitorBrightness(m.hPhysicalMonitor, target))
                    {
                        anySuccess = true;
                    }
                    else
                    {
                        int err = Marshal.GetLastWin32Error();
                        Debug.WriteLine($"[Brightness][DDC Set] Monitor[{i}] ({m.szPhysicalMonitorDescription}) failed, Win32Error={err}");
                    }
                }

                return anySuccess;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Brightness][DDC Set ex] {ex.Message}");
                return false;
            }
            finally
            {
                DestroyMonitors(monitors);
            }
        }
    }

    private static List<PHYSICAL_MONITOR> EnumeratePhysicalMonitors()
    {
        var result = new List<PHYSICAL_MONITOR>();

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (hMonitor, _, _, _) =>
        {
            if (GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count) && count > 0)
            {
                var arr = new PHYSICAL_MONITOR[count];
                if (GetPhysicalMonitorsFromHMONITOR(hMonitor, count, arr))
                    result.AddRange(arr);
            }
            return true;
        }, IntPtr.Zero);

        return result;
    }

    private static void DestroyMonitors(List<PHYSICAL_MONITOR> monitors)
    {
        if (monitors.Count == 0) return;
        var arr = monitors.ToArray();
        _ = DestroyPhysicalMonitors((uint)arr.Length, arr);
    }

    private static (string Output, string Error, int ExitCode) RunPowerShell(string command)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{command}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi);
        if (proc is null) return (string.Empty, "Failed to start powershell.exe", -1);

        string output = proc.StandardOutput.ReadToEnd();
        string error = proc.StandardError.ReadToEnd();
        proc.WaitForExit(2000);
        return (output, error, proc.ExitCode);
    }

    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, IntPtr lprcMonitor, IntPtr dwData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

    [DllImport("dxva2.dll", SetLastError = true)]
    private static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);
}