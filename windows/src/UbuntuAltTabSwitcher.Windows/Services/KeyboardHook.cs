using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using UbuntuAltTabSwitcher.Windows.Interop;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed class KeyboardHook : IDisposable
{
    private readonly SwitcherController _controller;
    private readonly NativeMethods.LowLevelKeyboardProc _callback;
    private readonly Dispatcher _dispatcher;
    private readonly HashSet<int> _swallowedKeyUps = new();
    private IntPtr _hook;
    private bool _switching;

    internal KeyboardHook(SwitcherController controller)
    {
        _controller = controller;
        _callback = HookCallback;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _controller.SessionEnded += EndSession;
    }

    internal void Install()
    {
        if (_hook != IntPtr.Zero)
            return;
        _hook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhKeyboardLl,
            _callback,
            NativeMethods.GetModuleHandle(null),
            0);
        if (_hook == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to install the Alt-Tab keyboard hook.");
    }

    public void Dispose()
    {
        _controller.SessionEnded -= EndSession;
        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int code, IntPtr message, IntPtr data)
    {
        if (code < 0)
            return NativeMethods.CallNextHookEx(_hook, code, message, data);

        try
        {
            var hookData = Marshal.PtrToStructure<NativeMethods.KeyboardHookData>(data);
            var key = (int)hookData.VirtualKeyCode;
            var isDown = message == (IntPtr)NativeMethods.WmKeyDown ||
                message == (IntPtr)NativeMethods.WmSysKeyDown;
            var isUp = message == (IntPtr)NativeMethods.WmKeyUp ||
                message == (IntPtr)NativeMethods.WmSysKeyUp;

            if (isUp && _swallowedKeyUps.Remove(key))
                return (IntPtr)1;

            if (isDown && _swallowedKeyUps.Contains(key) &&
                key != NativeMethods.VkTab &&
                key != NativeMethods.VkLeft &&
                key != NativeMethods.VkRight)
            {
                return (IntPtr)1;
            }

            if (IsAltKey(key) && isUp && _switching && !OtherAltIsDown(key))
            {
                Dispatch(_controller.Complete);
                _switching = false;
                return NativeMethods.CallNextHookEx(_hook, code, message, data);
            }

            var altDown = IsDown(NativeMethods.VkMenu) || (hookData.Flags & 0x20) != 0;
            var controlDown = IsDown(NativeMethods.VkControl);
            if (key == NativeMethods.VkTab && altDown && !controlDown)
            {
                if (isDown)
                {
                    _switching = true;
                    _swallowedKeyUps.Add(key);
                    var backward = IsDown(NativeMethods.VkShift);
                    Dispatch(() => _controller.BeginOrAdvance(backward));
                }
                return (IntPtr)1;
            }

            if (!_switching || !isDown)
                return NativeMethods.CallNextHookEx(_hook, code, message, data);

            if (key == NativeMethods.VkEscape)
            {
                SwallowKeyUp(key);
                _switching = false;
                Dispatch(_controller.Cancel);
                return (IntPtr)1;
            }
            if (key == NativeMethods.VkLeft || key == NativeMethods.VkRight)
            {
                SwallowKeyUp(key);
                var direction = key == NativeMethods.VkLeft ? -1 : 1;
                Dispatch(() => _controller.Advance(direction));
                return (IntPtr)1;
            }
            if (TryGetSlot(key, out var slot))
            {
                SwallowKeyUp(key);
                if (controlDown)
                    Dispatch(() => _controller.AssignSelectedToSlot(slot));
                else
                    Dispatch(() => _controller.ActivateSlot(slot));
                return (IntPtr)1;
            }
            if (key == NativeMethods.VkF4 || key == NativeMethods.VkW)
            {
                SwallowKeyUp(key);
                Dispatch(_controller.CloseSelected);
                return (IntPtr)1;
            }
        }
        catch
        {
            // A hook must fail open so normal keyboard input is never trapped.
        }

        return NativeMethods.CallNextHookEx(_hook, code, message, data);
    }

    private void EndSession() => _switching = false;

    private void Dispatch(Action action) =>
        _dispatcher.BeginInvoke(action, DispatcherPriority.Input);

    private void SwallowKeyUp(int key) => _swallowedKeyUps.Add(key);

    private static bool IsDown(int key) =>
        (NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0;

    private static bool IsAltKey(int key) =>
        key is NativeMethods.VkMenu or NativeMethods.VkLeftMenu or NativeMethods.VkRightMenu;

    private static bool OtherAltIsDown(int releasedKey) =>
        (releasedKey != NativeMethods.VkLeftMenu && IsDown(NativeMethods.VkLeftMenu)) ||
        (releasedKey != NativeMethods.VkRightMenu && IsDown(NativeMethods.VkRightMenu));

    private static bool TryGetSlot(int key, out int slot)
    {
        if (key >= NativeMethods.Vk0 && key <= NativeMethods.Vk9)
        {
            slot = key == NativeMethods.Vk0 ? 9 : key - NativeMethods.Vk0 - 1;
            return true;
        }
        if (key >= NativeMethods.VkNumPad0 && key <= NativeMethods.VkNumPad9)
        {
            slot = key == NativeMethods.VkNumPad0 ? 9 : key - NativeMethods.VkNumPad0 - 1;
            return true;
        }
        slot = -1;
        return false;
    }
}
