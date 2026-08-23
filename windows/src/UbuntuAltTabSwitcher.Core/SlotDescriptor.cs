namespace UbuntuAltTabSwitcher.Core;

public sealed record SlotDescriptor(
    string ExecutablePath,
    string ProcessName,
    string WindowClass,
    string Title)
{
    public static SlotDescriptor Normalize(SlotDescriptor? descriptor) => new(
        descriptor?.ExecutablePath?.Trim() ?? string.Empty,
        descriptor?.ProcessName?.Trim() ?? string.Empty,
        descriptor?.WindowClass?.Trim() ?? string.Empty,
        descriptor?.Title?.Trim() ?? string.Empty);

    public bool HasStableIdentity =>
        !string.IsNullOrWhiteSpace(ExecutablePath) ||
        !string.IsNullOrWhiteSpace(ProcessName) ||
        !string.IsNullOrWhiteSpace(WindowClass);
}
