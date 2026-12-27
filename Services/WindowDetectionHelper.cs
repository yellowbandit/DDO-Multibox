using System.Diagnostics;

namespace DdoLauncher.Services;

internal static class WindowDetectionHelper
{
    public static HashSet<int> GetDdoProcessIds()
    {
        var pids = new HashSet<int>();
        foreach (var name in new[] { "dndclient64", "dndclient" })
        {
            foreach (var proc in Process.GetProcessesByName(name))
            {
                try { pids.Add(proc.Id); } catch { }
                proc.Dispose();
            }
        }
        return pids;
    }

    public static bool MatchesFilters(string className, string title, string classFilter, string titleFilter, HashSet<int> ddoPids, int pid)
    {
        if (ddoPids.Contains(pid))
            return true;

        bool classMatch = string.IsNullOrWhiteSpace(classFilter) ||
            className.IndexOf(classFilter, StringComparison.OrdinalIgnoreCase) >= 0;
        bool titleMatch = string.IsNullOrWhiteSpace(titleFilter) ||
            title.IndexOf(titleFilter, StringComparison.OrdinalIgnoreCase) >= 0;
        return classMatch && titleMatch;
    }
}
