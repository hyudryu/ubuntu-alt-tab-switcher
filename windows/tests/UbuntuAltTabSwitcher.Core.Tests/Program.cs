using UbuntuAltTabSwitcher.Core;

var tests = new (string Name, Action Run)[]
{
    ("normalizes malformed and short bindings", NormalizeBindings),
    ("prefers duplicate-window title matches", PrefersExactTitle),
    ("restores slots independent of enumeration order", RestoresOrder),
    ("keeps reserved slots for closed windows", KeepsReservation),
    ("auto assigns only unreserved slots", AutoAssigns),
    ("places excess windows in overflow", AddsOverflow),
    ("swaps entries without mutating the source", Swaps),
    ("serializes the visible arrangement", Serializes),
};

var failures = 0;
foreach (var (name, run) in tests)
{
    try
    {
        run();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {name}: {error.Message}");
    }
}

return failures == 0 ? 0 : 1;

static SlotDescriptor Terminal(string title = "Terminal") => new(
    @"C:\Windows\System32\WindowsTerminal.exe", "WindowsTerminal", "CASCADIA_HOSTING_WINDOW_CLASS", title);

static SlotDescriptor Browser(string title = "GitHub") => new(
    @"C:\Program Files\Browser\browser.exe", "browser", "Chrome_WidgetWin_1", title);

static void NormalizeBindings()
{
    var result = SlotResolver.NormalizeBindings(new SlotDescriptor?[]
    {
        Terminal(),
        new("", "", "", "not stable"),
    }, 3);
    Equal(3, result.Count);
    Equal(Terminal(), result[0]);
    Null(result[1]);
    Null(result[2]);
}

static void PrefersExactTitle()
{
    var docs = Browser("Documentation");
    var mail = Browser("Inbox");
    True(SlotResolver.MatchScore(docs, docs) > SlotResolver.MatchScore(docs, mail));
}

static void RestoresOrder()
{
    var result = SlotResolver.Resolve(
        new[] { Browser(), Terminal() },
        new SlotDescriptor?[] { Terminal(), Browser(), null },
        autoAssign: false,
        slotCount: 3);
    Equal(1, result.Entries[0].DescriptorIndex);
    Equal(0, result.Entries[1].DescriptorIndex);
    Null(result.Entries[2].Descriptor);
}

static void KeepsReservation()
{
    var result = SlotResolver.Resolve(
        new[] { Browser() },
        new SlotDescriptor?[] { Terminal(), Browser(), null },
        slotCount: 3);
    Null(result.Entries[0].Descriptor);
    Equal(Browser().ExecutablePath, result.Entries[1].Descriptor?.ExecutablePath);
}

static void AutoAssigns()
{
    var editor = new SlotDescriptor(@"C:\Program Files\Editor\editor.exe", "editor", "Editor", "Project");
    var result = SlotResolver.Resolve(
        new[] { Browser(), editor },
        new SlotDescriptor?[] { Terminal(), Browser(), null },
        slotCount: 3);
    Equal(editor.ExecutablePath, result.Entries[2].Descriptor?.ExecutablePath);
    True(result.Changed);
}

static void AddsOverflow()
{
    var result = SlotResolver.Resolve(
        new[] { Terminal(), Browser(), Browser("Docs") },
        Array.Empty<SlotDescriptor?>(),
        slotCount: 2);
    Equal(3, result.Entries.Count);
    Equal("Docs", result.Entries[2].Descriptor?.Title);
}

static void Swaps()
{
    var source = SlotResolver.Resolve(
        new[] { Terminal(), Browser() },
        Array.Empty<SlotDescriptor?>(),
        slotCount: 2).Entries;
    var swapped = SlotResolver.Swap(source, 0, 1);
    Equal(Browser().ExecutablePath, swapped[0].Descriptor?.ExecutablePath);
    Equal(Terminal().ExecutablePath, source[0].Descriptor?.ExecutablePath);
}

static void Serializes()
{
    var entries = new[]
    {
        new ResolvedSlot(0, null, Browser(), 0),
        new ResolvedSlot(1, Terminal(), null, -1),
    };
    var bindings = SlotResolver.BindingsFromEntries(entries, 2);
    Equal(Browser().ExecutablePath, bindings[0]?.ExecutablePath);
    Equal(Terminal().ExecutablePath, bindings[1]?.ExecutablePath);
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected {expected}, got {actual}");
}

static void Null(object? value)
{
    if (value is not null)
        throw new InvalidOperationException($"Expected null, got {value}");
}

static void True(bool value)
{
    if (!value)
        throw new InvalidOperationException("Expected true");
}
