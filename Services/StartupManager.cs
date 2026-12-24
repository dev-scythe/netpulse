using Microsoft.Win32;
using System.Diagnostics;

namespace NetPulse;

public static class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "NetPulse";

    public static void Apply(bool enabled)
    {
        using var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
                           ?? throw new InvalidOperationException("Unable to open the current-user startup registry key.");

        if (enabled)
        {
            var executablePath = Environment.ProcessPath
                                 ?? Process.GetCurrentProcess().MainModule?.FileName
                                 ?? throw new InvalidOperationException("Unable to locate the NetPulse executable.");
            runKey.SetValue(ValueName, $"\"{executablePath}\"");
        }
        else
        {
            runKey.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
