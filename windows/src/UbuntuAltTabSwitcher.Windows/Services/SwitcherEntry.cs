using System;
using UbuntuAltTabSwitcher.Core;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed record SwitcherEntry(
    int Index,
    SlotDescriptor? Binding,
    WindowInfo? Window);
