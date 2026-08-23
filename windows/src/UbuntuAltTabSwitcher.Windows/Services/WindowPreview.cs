using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using UbuntuAltTabSwitcher.Windows.Interop;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal static class WindowPreview
{
    internal static BitmapSource? Capture(IntPtr window, int maximumWidth, int maximumHeight)
    {
        if (!NativeMethods.GetWindowRect(window, out var rect) ||
            rect.Width <= 0 || rect.Height <= 0)
        {
            return null;
        }

        var scale = Math.Min(
            1d,
            Math.Min((double)maximumWidth / rect.Width, (double)maximumHeight / rect.Height));
        var width = Math.Max(1, (int)Math.Round(rect.Width * scale));
        var height = Math.Max(1, (int)Math.Round(rect.Height * scale));
        var windowDc = NativeMethods.GetWindowDC(window);
        if (windowDc == IntPtr.Zero)
            return null;

        var sourceDc = NativeMethods.CreateCompatibleDC(windowDc);
        var sourceBitmap = NativeMethods.CreateCompatibleBitmap(windowDc, rect.Width, rect.Height);
        var oldSource = NativeMethods.SelectObject(sourceDc, sourceBitmap);
        IntPtr scaledDc = IntPtr.Zero;
        IntPtr scaledBitmap = IntPtr.Zero;
        IntPtr oldScaled = IntPtr.Zero;

        try
        {
            var rendered = NativeMethods.PrintWindow(
                window,
                sourceDc,
                NativeMethods.PwRenderFullContent);
            if (!rendered)
            {
                rendered = NativeMethods.BitBlt(
                    sourceDc, 0, 0, rect.Width, rect.Height,
                    windowDc, 0, 0, NativeMethods.SrcCopy);
            }
            if (!rendered)
                return null;

            scaledDc = NativeMethods.CreateCompatibleDC(windowDc);
            scaledBitmap = NativeMethods.CreateCompatibleBitmap(windowDc, width, height);
            oldScaled = NativeMethods.SelectObject(scaledDc, scaledBitmap);
            SetStretchBltMode(scaledDc, 4);
            if (!StretchBlt(
                    scaledDc, 0, 0, width, height,
                    sourceDc, 0, 0, rect.Width, rect.Height,
                    NativeMethods.SrcCopy))
            {
                return null;
            }

            var image = Imaging.CreateBitmapSourceFromHBitmap(
                scaledBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        finally
        {
            if (oldScaled != IntPtr.Zero)
                NativeMethods.SelectObject(scaledDc, oldScaled);
            if (scaledBitmap != IntPtr.Zero)
                NativeMethods.DeleteObject(scaledBitmap);
            if (scaledDc != IntPtr.Zero)
                NativeMethods.DeleteDC(scaledDc);
            NativeMethods.SelectObject(sourceDc, oldSource);
            NativeMethods.DeleteObject(sourceBitmap);
            NativeMethods.DeleteDC(sourceDc);
            NativeMethods.ReleaseDC(window, windowDc);
        }
    }

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern int SetStretchBltMode(IntPtr deviceContext, int mode);

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern bool StretchBlt(
        IntPtr destination,
        int destinationX,
        int destinationY,
        int destinationWidth,
        int destinationHeight,
        IntPtr source,
        int sourceX,
        int sourceY,
        int sourceWidth,
        int sourceHeight,
        int operation);
}
