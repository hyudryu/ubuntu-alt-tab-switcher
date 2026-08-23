namespace UbuntuAltTabSwitcher.Core;

public sealed record ResolvedSlot(
    int Slot,
    SlotDescriptor? Binding,
    SlotDescriptor? Descriptor,
    int DescriptorIndex);

public sealed record SlotResolution(
    IReadOnlyList<ResolvedSlot> Entries,
    IReadOnlyList<SlotDescriptor?> Bindings,
    bool Changed);
