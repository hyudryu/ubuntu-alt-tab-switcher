using System;
using System.Threading;
using System.Windows;
using UbuntuAltTabSwitcher.Windows.Services;

namespace UbuntuAltTabSwitcher.Windows;

public partial class App : System.Windows.Application
{
    private const string MutexName = "Local\\UbuntuAltTabSwitcher.Windows";
    private Mutex? _instanceMutex;
    private bool _ownsMutex;
    private SwitcherController? _controller;
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            System.Windows.MessageBox.Show(
                "Ubuntu Alt-Tab Switcher is already running.",
                "Alt-Tab Switcher",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }
        _ownsMutex = true;

        _controller = new SwitcherController();
        _tray = new TrayService(_controller, Shutdown);
        _controller.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _tray?.Dispose();
        if (_ownsMutex)
            _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
