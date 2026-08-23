using System.Collections.Generic;
using UbuntuAltTabSwitcher.Core;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed class AppSettings
{
    public bool AutoAssignSlots { get; set; } = true;
    public bool RefreshPreviews { get; set; } = true;
    public List<SlotDescriptor?> Bindings { get; set; } = new();
}
