using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using DdoLauncher.Models;
using DdoLauncher.Native;

namespace DdoLauncher.Services;

public class WindowManagerService
{
    private readonly ConfigService _config;
    private List<DetectedWindow> _cachedWindows = new();

    public IReadOnlyList<DetectedWindow> CachedWindows => _cachedWindows.AsReadOnly();

    public WindowManagerService(ConfigService config)
    {
        _config = config;
    }

    public List<DetectedWindow> EnumerateDdoWindows()
    {
        var results = new List<DetectedWindow>();
        string classFilter = _config.Settings.WindowClassFilter;
        string titleFilter = _config.Settings.WindowTitleFilter;
        var ddoPids = WindowDetectionHelper.GetDdoProcessIds();

        NativeMethods.EnumWindows((hWnd, lParam) =>
        {
            if (!NativeMethods.IsWindowVisible(hWnd))
                return true;

            var titleBuilder = new StringBuilder(256);
            NativeMethods.GetWindowText(hWnd, titleBuilder, 256);
            string title = titleBuilder.ToString();

            var classBuilder = new StringBuilder(256);
            NativeMethods.GetClassName(hWnd, classBuilder, 256);
            string className = classBuilder.ToString();

            NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);

            if (WindowDetectionHelper.MatchesFilters(className, title, classFilter, titleFilter, ddoPids, (int)pid))
            {
                NativeMethods.GetWindowRect(hWnd, out var rect);
                var placement = new NativeMethods.WINDOWPLACEMENT();
                placement.Length = Marshal.SizeOf<NativeMethods.WINDOWPLACEMENT>();
                NativeMethods.GetWindowPlacement(hWnd, ref placement);

                results.Add(new DetectedWindow
                {
                    Handle = hWnd,
                    ProcessId = (int)pid,
                    Title = title,
                    ClassName = className,
                    X = rect.Left,
                    Y = rect.Top,
                    Width = rect.Right - rect.Left,
                    Height = rect.Bottom - rect.Top,
                    IsMinimized = placement.ShowCmd == NativeMethods.SW_SHOWMINIMIZED,
                    IsMaximized = placement.ShowCmd == NativeMethods.SW_SHOWMAXIMIZED
                });
            }

            return true;
        }, IntPtr.Zero);

        _cachedWindows = results;
        return results;
    }

    public void MoveWindow(IntPtr hWnd, int x, int y, int width, int height)
    {
        if (hWnd == IntPtr.Zero) return;
        NativeMethods.MoveWindow(hWnd, x, y, width, height, true);
    }

    public void RestoreWindow(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero) return;
        NativeMethods.ShowWindow(hWnd, NativeMethods.SW_RESTORE);
    }

    public void BringToForeground(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero) return;
        NativeMethods.SetForegroundWindow(hWnd);
    }

    public List<MonitorDisplay> GetMonitors()
    {
        var monitors = new List<MonitorDisplay>();
        int index = 0;

        NativeMethods.MonitorEnumProc callback = (IntPtr hMonitor, IntPtr hdc, ref NativeMethods.RECT lprcMonitor, IntPtr dwData) =>
        {
            var mi = new NativeMethods.MONITORINFO();
            mi.cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>();
            if (NativeMethods.GetMonitorInfo(hMonitor, ref mi))
            {
                var name = mi.szDevice ?? string.Empty;
                if (name.Contains('\\'))
                    name = name[(name.LastIndexOf('\\') + 1)..];

                monitors.Add(new MonitorDisplay
                {
                    Index = index,
                    Name = name,
                    IsPrimary = (mi.dwFlags & 1) != 0,
                    WorkLeft = mi.rcWork.Left,
                    WorkTop = mi.rcWork.Top,
                    WorkWidth = mi.rcWork.Right - mi.rcWork.Left,
                    WorkHeight = mi.rcWork.Bottom - mi.rcWork.Top
                });
                index++;
            }
            return true;
        };

        NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);

        monitors = monitors.OrderBy(m => m.WorkLeft).ThenBy(m => m.WorkTop).ToList();
        for (int i = 0; i < monitors.Count; i++)
            monitors[i].Index = i;

        return monitors;
    }

    public List<WindowRect> CalculateGrid(int monitorIndex, int windowCount, List<MonitorDisplay> monitors)
    {
        var monitor = monitors.FirstOrDefault(m => m.Index == monitorIndex);
        if (monitor == null || windowCount == 0)
            return new List<WindowRect>();

        int cols = (int)Math.Ceiling(Math.Sqrt(windowCount));
        int rows = (int)Math.Ceiling((double)windowCount / cols);

        // Compute per-column widths distributing any remainder evenly
        int baseW = monitor.WorkWidth / cols;
        int remW = monitor.WorkWidth % cols;
        int[] colWidths = new int[cols];
        for (int c = 0; c < cols; c++)
            colWidths[c] = baseW + (c < remW ? 1 : 0);

        // Compute per-row heights distributing any remainder evenly
        int baseH = monitor.WorkHeight / rows;
        int remH = monitor.WorkHeight % rows;
        int[] rowHeights = new int[rows];
        for (int r = 0; r < rows; r++)
            rowHeights[r] = baseH + (r < remH ? 1 : 0);

        int margin = _config.Settings.MarginPixels;

        var positions = new List<WindowRect>();
        for (int i = 0; i < windowCount; i++)
        {
            int col = i % cols;
            int row = i / cols;

            // Accumulate widths/heights of previous columns/rows for position
            int x = monitor.WorkLeft;
            for (int c = 0; c < col; c++)
                x += colWidths[c];

            int y = monitor.WorkTop;
            for (int r = 0; r < row; r++)
                y += rowHeights[r];

            positions.Add(new WindowRect
            {
                Left = x + margin,
                Top = y + margin,
                Width = colWidths[col] - margin * 2,
                Height = rowHeights[row] - margin * 2
            });
        }
        return positions;
    }

    public void ApplyPositions(List<(IntPtr hWnd, WindowRect rect)> windows)
    {
        foreach (var (hWnd, rect) in windows)
        {
            RestoreWindow(hWnd);
            Thread.Sleep(100);
            MoveWindow(hWnd, rect.Left, rect.Top, rect.Width, rect.Height);
        }
    }

    public void CaptureLayout(List<DetectedWindow> windows)
    {
        try
        {
            _config.Settings.WindowLayouts.Clear();
            for (int i = 0; i < windows.Count; i++)
            {
                var w = windows[i];
                NativeMethods.GetWindowRect(w.Handle, out var rect);
                _config.Settings.WindowLayouts[(i + 1).ToString()] = new WindowRect
                {
                    Left = rect.Left,
                    Top = rect.Top,
                    Width = rect.Right - rect.Left,
                    Height = rect.Bottom - rect.Top
                };
            }
            _config.Save();
        }
        catch { }
    }

    public int ApplyLayout(List<DetectedWindow> windows)
    {
        int applied = 0;
        try
        {
            for (int i = 0; i < windows.Count; i++)
            {
                var label = (i + 1).ToString();
                if (_config.Settings.WindowLayouts.TryGetValue(label, out var rect))
                {
                    MoveWindow(windows[i].Handle, rect.Left, rect.Top, rect.Width, rect.Height);
                    applied++;
                }
            }
        }
        catch { }
        return applied;
    }

    public int AutoTileSlaves(int monitorIndex, List<DetectedWindow> windows)
    {
        if (windows.Count == 0) return 0;

        var monitors = GetMonitors();
        var positions = CalculateGrid(monitorIndex, windows.Count, monitors);
        var pairs = windows.Select((w, i) => (w.Handle, positions[i])).ToList();
        ApplyPositions(pairs);
        return windows.Count;
    }

    public void ArrangeMasterOnMonitor(int monitorIndex = 1, IntPtr masterHwnd = default)
    {
        if (masterHwnd == IntPtr.Zero) return;

        var monitors = GetMonitors();
        int idx = monitorIndex - 1;
        if (idx < 0 || idx >= monitors.Count) return;

        RestoreWindow(masterHwnd);
        Thread.Sleep(100);
        NativeMethods.GetWindowRect(masterHwnd, out var rect);
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;

        var target = monitors[idx];
        int cx = target.WorkLeft + (target.WorkWidth - width) / 2;
        int cy = target.WorkTop + (target.WorkHeight - height) / 2;
        MoveWindow(masterHwnd, cx, cy, width, height);
    }

    public void ArrangeSlavesOnMonitor(int monitorIndex = 1, List<IntPtr>? slaveHwnds = null)
    {
        if (slaveHwnds == null || slaveHwnds.Count == 0) return;

        var monitors = GetMonitors();
        int idx = monitorIndex - 1;
        if (idx < 0 || idx >= monitors.Count) return;

        var slaves = slaveHwnds
            .Select(h =>
            {
                NativeMethods.GetWindowRect(h, out var rect);
                return new DetectedWindow
                {
                    Handle = h,
                    Width = rect.Right - rect.Left,
                    Height = rect.Bottom - rect.Top,
                    X = rect.Left,
                    Y = rect.Top
                };
            })
            .ToList();

        AutoTileSlaves(idx, slaves);
    }

}

public class DetectedWindow
{
    public IntPtr Handle { get; set; }
    public int ProcessId { get; set; }
    public string Title { get; set; } = "";
    public string ClassName { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool IsMinimized { get; set; }
    public bool IsMaximized { get; set; }
}
