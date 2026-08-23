using System;
using UbuntuAltTabSwitcher.Windows.Interop;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal static class WindowActivator
{
    internal static void Activate(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
            return;
        if (NativeMethods.IsIconic(handle))
            NativeMethods.ShowWindowAsync(handle, NativeMethods.SwRestore);
        NativeMethods.BringWindowToTop(handle);
        if (NativeMethods.SetForegroundWindow(handle) &&
            NativeMethods.GetForegroundWindow() == handle)
        {
            return;
        }

        var foreground = NativeMethods.GetForegroundWindow();
        var currentThread = NativeMethods.GetCurrentThreadId();
        var foregroundThread = foreground == IntPtr.Zero
            ? 0
            : NativeMethods.GetWindowThreadProcessId(foreground, out _);
        var targetThread = NativeMethods.GetWindowThreadProcessId(handle, out _);
        var attachedForeground = false;
        var attachedTarget = false;
        try
        {
            if (foregroundThread != 0 && foregroundThread != currentThread)
            {
                attachedForeground = NativeMethods.AttachThreadInput(
                    currentThread, foregroundThread, true);
            }
            if (targetThread != 0 && targetThread != currentThread)
            {
                attachedTarget = NativeMethods.AttachThreadInput(
                    currentThread, targetThread, true);
            }

            NativeMethods.BringWindowToTop(handle);
            NativeMethods.SetForegroundWindow(handle);
        }
        finally
        {
            if (attachedTarget)
                NativeMethods.AttachThreadInput(currentThread, targetThread, false);
            if (attachedForeground)
                NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
        }
    }

    internal static void RequestClose(IntPtr handle)
    {
        if (handle != IntPtr.Zero)
            NativeMethods.PostMessage(handle, NativeMethods.WmClose, IntPtr.Zero, IntPtr.Zero);
    }
}
