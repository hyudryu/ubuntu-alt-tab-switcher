using System;
using Microsoft.Win32;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal static class AutoStartService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "UbuntuAltTabSwitcher";

    internal static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: false);
            return key?.GetValue(ValueName) is string value &&
                !string.IsNullOrWhiteSpace(value);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, writable: true);
            if (!value)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                return;
            }

            var executable = Environment.ProcessPath ??
                throw new InvalidOperationException("The application executable path is unavailable.");
            key.SetValue(ValueName, $"\"{executable}\"");
        }
    }
}
