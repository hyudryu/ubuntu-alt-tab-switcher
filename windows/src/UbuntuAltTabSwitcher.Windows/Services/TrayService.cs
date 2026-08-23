using System;
using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace UbuntuAltTabSwitcher.Windows.Services;

internal sealed class TrayService : IDisposable
{
    private readonly SwitcherController _controller;
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ToolStripMenuItem _autoAssign;
    private readonly Forms.ToolStripMenuItem _refreshPreviews;
    private readonly Forms.ToolStripMenuItem _startWithWindows;

    internal TrayService(SwitcherController controller, Action exit)
    {
        _controller = controller;
        _autoAssign = new Forms.ToolStripMenuItem("Automatically assign new windows")
        {
            Checked = controller.AutoAssignSlots,
            CheckOnClick = true,
        };
        _autoAssign.CheckedChanged += (_, _) => controller.AutoAssignSlots = _autoAssign.Checked;

        _refreshPreviews = new Forms.ToolStripMenuItem("Refresh previews while open")
        {
            Checked = controller.RefreshPreviews,
            CheckOnClick = true,
        };
        _refreshPreviews.CheckedChanged += (_, _) => controller.RefreshPreviews = _refreshPreviews.Checked;

        _startWithWindows = new Forms.ToolStripMenuItem("Start with Windows")
        {
            Checked = AutoStartService.IsEnabled,
            CheckOnClick = true,
        };
        _startWithWindows.CheckedChanged += (_, _) =>
        {
            try
            {
                AutoStartService.IsEnabled = _startWithWindows.Checked;
            }
            catch (Exception error)
            {
                System.Windows.MessageBox.Show(error.Message, "Unable to update startup setting");
                _startWithWindows.Checked = AutoStartService.IsEnabled;
            }
        };

        var reset = new Forms.ToolStripMenuItem("Reset numbered slots");
        reset.Click += (_, _) =>
        {
            if (System.Windows.MessageBox.Show(
                    "Clear all saved window-slot assignments?",
                    "Reset slots",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _controller.ResetBindings();
            }
        };

        var quit = new Forms.ToolStripMenuItem("Exit");
        quit.Click += (_, _) => exit();

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripLabel("Hold Alt and press Tab to open"));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_autoAssign);
        menu.Items.Add(_refreshPreviews);
        menu.Items.Add(_startWithWindows);
        menu.Items.Add(reset);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(quit);

        _icon = new Forms.NotifyIcon
        {
            Text = "Predictable Alt-Tab Switcher",
            Icon = SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true,
        };
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }
}
