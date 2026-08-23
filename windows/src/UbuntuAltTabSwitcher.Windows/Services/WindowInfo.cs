using System;
using UbuntuAltTabSwitcher.Core;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed record WindowInfo(
    IntPtr Handle,
    SlotDescriptor Descriptor,
    string DisplayTitle);
