using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using UbuntuAltTabSwitcher.Core;
using UbuntuAltTabSwitcher.Windows.Interop;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed class SwitcherController : IDisposable
{
    private readonly WindowCatalog _catalog = new();
    private readonly SettingsStore _store = new();
    private readonly SwitcherWindow _window = new();
    private AppSettings _settings;
    private KeyboardHook? _hook;
    private List<SwitcherEntry> _entries = new();
    private int _selectedIndex = -1;
    private IntPtr _foregroundWindow;

    internal event Action? SessionEnded;

    internal SwitcherController()
    {
        _settings = _store.Load();
        _window.SelectRequested += Select;
        _window.ActivateRequested += ActivateIndex;
        _window.SwapRequested += Swap;
    }

    internal void Start()
    {
        _hook = new KeyboardHook(this);
        _hook.Install();
    }

    internal void BeginOrAdvance(bool backward)
    {
        if (_window.IsVisible)
        {
            Advance(backward ? -1 : 1);
            return;
        }

        _settings = _store.Load();
        _foregroundWindow = NativeMethods.GetForegroundWindow();
        var windows = _catalog.GetWindows();
        var descriptors = windows.Select(window => window.Descriptor).ToList();
        var resolution = SlotResolver.Resolve(
            descriptors,
            _settings.Bindings,
            _settings.AutoAssignSlots);

        _entries = resolution.Entries.Select((entry, index) => new SwitcherEntry(
            index,
            entry.Binding,
            entry.DescriptorIndex >= 0 ? windows[entry.DescriptorIndex] : null)).ToList();

        if (resolution.Changed)
        {
            _settings.Bindings = resolution.Bindings.ToList();
            _store.Save(_settings);
        }

        if (!_entries.Any(entry => entry.Window is not null))
            return;

        var focusedIndex = _entries.FindIndex(entry => entry.Window?.Handle == _foregroundWindow);
        _selectedIndex = focusedIndex >= 0
            ? FindNextOccupied(focusedIndex, backward ? -1 : 1)
            : FindNextOccupied(backward ? 0 : _entries.Count - 1, backward ? -1 : 1);
        Render();
    }

    internal void Advance(int direction)
    {
        if (!_window.IsVisible || _entries.Count == 0)
            return;
        _selectedIndex = FindNextOccupied(_selectedIndex, direction);
        _window.UpdateSelection(_selectedIndex);
    }

    internal void ActivateSlot(int slot)
    {
        if (slot < 0 || slot >= SlotResolver.SlotCount || slot >= _entries.Count)
            return;
        if (_entries[slot].Window is null)
            return;
        ActivateIndex(slot);
    }

    internal void AssignSelectedToSlot(int slot)
    {
        if (!_window.IsVisible || _selectedIndex < 0 ||
            slot < 0 || slot >= SlotResolver.SlotCount ||
            slot >= _entries.Count || _entries[_selectedIndex].Window is null)
        {
            return;
        }

        Swap(_selectedIndex, slot);
    }

    internal void Complete()
    {
        if (!_window.IsVisible)
            return;
        var selected = _selectedIndex >= 0 && _selectedIndex < _entries.Count
            ? _entries[_selectedIndex].Window
            : null;
        _window.Hide();
        if (selected is not null)
            WindowActivator.Activate(selected.Handle);
        SessionEnded?.Invoke();
    }

    internal void Cancel()
    {
        if (_window.IsVisible)
            _window.Hide();
        if (_foregroundWindow != IntPtr.Zero)
            WindowActivator.Activate(_foregroundWindow);
        SessionEnded?.Invoke();
    }

    internal void CloseSelected()
    {
        if (!_window.IsVisible || _selectedIndex < 0 || _selectedIndex >= _entries.Count)
            return;
        var selected = _entries[_selectedIndex];
        if (selected.Window is null)
            return;

        WindowActivator.RequestClose(selected.Window.Handle);
        if (_selectedIndex < SlotResolver.SlotCount)
        {
            _entries[_selectedIndex] = selected with { Window = null };
        }
        else
        {
            _entries.RemoveAt(_selectedIndex);
            ReindexEntries();
        }

        if (_entries.Any(entry => entry.Window is not null))
        {
            _selectedIndex = FindNextOccupied(
                Math.Min(_selectedIndex, _entries.Count - 1), 1);
            Render();
        }
        else
        {
            Cancel();
        }
    }

    internal void ResetBindings()
    {
        _store.ResetBindings();
        _settings = _store.Load();
    }

    internal bool AutoAssignSlots
    {
        get => _settings.AutoAssignSlots;
        set
        {
            _settings.AutoAssignSlots = value;
            _store.Save(_settings);
        }
    }

    internal bool RefreshPreviews
    {
        get => _settings.RefreshPreviews;
        set
        {
            _settings.RefreshPreviews = value;
            _store.Save(_settings);
        }
    }

    public void Dispose()
    {
        _hook?.Dispose();
        _window.Close();
    }

    private void Select(int index)
    {
        if (index < 0 || index >= _entries.Count)
            return;
        _selectedIndex = index;
        _window.UpdateSelection(index);
    }

    private void ActivateIndex(int index)
    {
        Select(index);
        Complete();
    }

    private void Swap(int first, int second)
    {
        if (first < 0 || second < 0 || first >= _entries.Count || second >= _entries.Count)
            return;

        var fixedIndex = first < SlotResolver.SlotCount ? first : second;
        var overflowIndex = first >= SlotResolver.SlotCount ? first : second;
        var movesOverflowIntoEmptySlot = fixedIndex < SlotResolver.SlotCount &&
            overflowIndex >= SlotResolver.SlotCount &&
            _entries[fixedIndex].Window is null &&
            _entries[overflowIndex].Window is not null;
        if (movesOverflowIntoEmptySlot)
        {
            _entries[fixedIndex] = _entries[overflowIndex];
            _entries.RemoveAt(overflowIndex);
            ReindexEntries();
            _selectedIndex = fixedIndex;
            PersistEntries();
            Render();
            return;
        }

        (_entries[first], _entries[second]) = (_entries[second], _entries[first]);
        ReindexEntries();
        _selectedIndex = second;
        PersistEntries();
        Render();
    }

    private void PersistEntries()
    {
        var modelEntries = _entries.Select((entry, index) => new ResolvedSlot(
            index,
            entry.Binding,
            entry.Window?.Descriptor,
            entry.Window is null ? -1 : index)).ToList();
        _settings.Bindings = SlotResolver.BindingsFromEntries(modelEntries).ToList();
        _store.Save(_settings);
    }

    private void ReindexEntries()
    {
        for (var index = 0; index < _entries.Count; index++)
            _entries[index] = _entries[index] with { Index = index };
    }

    private int FindNextOccupied(int start, int direction)
    {
        for (var offset = 1; offset <= _entries.Count; offset++)
        {
            var index = ((start + direction * offset) % _entries.Count + _entries.Count) % _entries.Count;
            if (_entries[index].Window is not null)
                return index;
        }
        return Math.Max(0, start);
    }

    private void Render()
    {
        _window.Present(
            _entries,
            _selectedIndex,
            _foregroundWindow,
            _settings.RefreshPreviews);
    }
}
