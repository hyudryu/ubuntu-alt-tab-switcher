using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UbuntuAltTabSwitcher.Core;
using UbuntuAltTabSwitcher.Windows.Interop;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed class WindowCatalog
{
    private readonly uint _ownProcessId = (uint)Environment.ProcessId;

    internal IReadOnlyList<WindowInfo> GetWindows()
    {
        var windows = new List<WindowInfo>();
        NativeMethods.EnumWindows((handle, _) =>
        {
            var window = TryDescribe(handle);
            if (window is not null)
                windows.Add(window);
            return true;
        }, IntPtr.Zero);
        return windows;
    }

    private WindowInfo? TryDescribe(IntPtr handle)
    {
        if (!NativeMethods.IsWindowVisible(handle) || !IsAltTabWindow(handle))
            return null;

        NativeMethods.GetWindowThreadProcessId(handle, out var processId);
        if (processId == 0 || processId == _ownProcessId)
            return null;

        var titleLength = NativeMethods.GetWindowTextLength(handle);
        if (titleLength <= 0)
            return null;

        var titleBuffer = new StringBuilder(titleLength + 1);
        NativeMethods.GetWindowText(handle, titleBuffer, titleBuffer.Capacity);
        var title = titleBuffer.ToString().Trim();
        if (title.Length == 0)
            return null;

        if (NativeMethods.DwmGetWindowAttribute(
                handle,
                NativeMethods.DwmwaCloaked,
                out var cloaked,
                sizeof(int)) == 0 && cloaked != 0)
        {
            return null;
        }

        var classBuffer = new StringBuilder(256);
        NativeMethods.GetClassName(handle, classBuffer, classBuffer.Capacity);

        var executablePath = string.Empty;
        var processName = string.Empty;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            processName = process.ProcessName;
            try
            {
                executablePath = process.MainModule?.FileName ?? string.Empty;
            }
            catch
            {
                // Protected and elevated processes may not expose their path.
            }
        }
        catch
        {
            return null;
        }

        var descriptor = SlotDescriptor.Normalize(new SlotDescriptor(
            executablePath,
            processName,
            classBuffer.ToString(),
            title));
        return descriptor.HasStableIdentity
            ? new WindowInfo(handle, descriptor, title)
            : null;
    }

    private static bool IsAltTabWindow(IntPtr handle)
    {
        var extendedStyle = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlExStyle).ToInt64();
        var isToolWindow = (extendedStyle & NativeMethods.WsExToolWindow) != 0;
        var isAppWindow = (extendedStyle & NativeMethods.WsExAppWindow) != 0;
        var noActivate = (extendedStyle & NativeMethods.WsExNoActivate) != 0;
        if (noActivate || (isToolWindow && !isAppWindow))
            return false;

        var rootOwner = NativeMethods.GetAncestor(handle, NativeMethods.GaRootOwner);
        var candidate = rootOwner;
        while (true)
        {
            var popup = NativeMethods.GetLastActivePopup(candidate);
            if (popup == candidate)
                break;
            if (NativeMethods.IsWindowVisible(popup))
            {
                candidate = popup;
                break;
            }
            candidate = popup;
        }

        return candidate == handle;
    }
}
