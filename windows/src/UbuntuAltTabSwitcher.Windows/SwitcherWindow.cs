using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using UbuntuAltTabSwitcher.Windows.Services;
using UbuntuAltTabSwitcher.Windows.Interop;
using Forms = System.Windows.Forms;
using Brush = System.Windows.Media.Brush;
using DragEventArgs = System.Windows.DragEventArgs;
using Image = System.Windows.Controls.Image;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;

namespace UbuntuAltTabSwitcher.Windows;

internal sealed class SwitcherWindow : Window
{
    private static readonly Brush PanelBrush = new SolidColorBrush(Color.FromArgb(245, 25, 27, 34));
    private static readonly Brush CardBrush = new SolidColorBrush(Color.FromArgb(255, 48, 51, 63));
    private static readonly Brush EmptyBrush = new SolidColorBrush(Color.FromArgb(255, 37, 39, 48));
    private static readonly Brush SelectedBrush = new SolidColorBrush(Color.FromRgb(242, 138, 49));
    private readonly StackPanel _itemsPanel = new() { Orientation = Orientation.Horizontal };
    private readonly Dictionary<int, Border> _cards = new();
    private readonly Dictionary<int, Image> _previews = new();
    private readonly DispatcherTimer _previewTimer;
    private IReadOnlyList<SwitcherEntry> _entries = Array.Empty<SwitcherEntry>();
    private int _selectedIndex;
    private Point? _dragStart;
    private int _dragIndex = -1;
    private bool _refreshPreviews;
    private bool _previewRefreshRunning;

    internal event Action<int>? SelectRequested;
    internal event Action<int>? ActivateRequested;
    internal event Action<int, int>? SwapRequested;

    internal SwitcherWindow()
    {
        Title = "Alt-Tab Switcher";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        MaxWidth = SystemParameters.PrimaryScreenWidth - 40;

        var scroll = new ScrollViewer
        {
            Content = _itemsPanel,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(8),
        };
        Content = new Border
        {
            Background = PanelBrush,
            BorderBrush = new SolidColorBrush(Color.FromRgb(77, 81, 97)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(10),
            Child = scroll,
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 24,
                ShadowDepth = 8,
                Opacity = 0.5,
            },
        };

        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _previewTimer.Tick += (_, _) => RefreshPreviews();
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlExStyle).ToInt64();
            style |= NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate;
            NativeMethods.SetWindowLongPtr(handle, NativeMethods.GwlExStyle, new IntPtr(style));
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && _refreshPreviews)
                _previewTimer.Start();
            else
                _previewTimer.Stop();
        };
    }

    internal void Present(
        IReadOnlyList<SwitcherEntry> entries,
        int selectedIndex,
        IntPtr foregroundWindow,
        bool refreshPreviews)
    {
        _entries = entries;
        _selectedIndex = selectedIndex;
        _itemsPanel.Children.Clear();
        _cards.Clear();
        _previews.Clear();

        for (var index = 0; index < entries.Count; index++)
            _itemsPanel.Children.Add(CreateCard(entries[index], index));

        UpdateSelection(selectedIndex);
        _refreshPreviews = refreshPreviews;
        _previewTimer.IsEnabled = refreshPreviews && IsVisible;
        if (!IsVisible)
            Show();
        PlaceOnForegroundMonitor(foregroundWindow);
        RefreshPreviews();
    }

    internal void UpdateSelection(int selectedIndex)
    {
        _selectedIndex = selectedIndex;
        foreach (var (index, card) in _cards)
        {
            card.BorderBrush = index == selectedIndex ? SelectedBrush : Brushes.Transparent;
            card.BorderThickness = index == selectedIndex
                ? new Thickness(3)
                : new Thickness(3);
        }

        if (_cards.TryGetValue(selectedIndex, out var selected))
            selected.BringIntoView();
    }

    internal new void Hide()
    {
        _previewTimer.Stop();
        base.Hide();
    }

    private Border CreateCard(SwitcherEntry entry, int index)
    {
        var preview = new Image
        {
            Width = 144,
            Height = 96,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _previews[index] = preview;

        var previewContainer = new Grid
        {
            Width = 154,
            Height = 108,
            Background = entry.Window is null ? EmptyBrush : Brushes.Black,
        };
        previewContainer.Children.Add(preview);
        if (entry.Window is null)
        {
            previewContainer.Children.Add(new TextBlock
            {
                Text = entry.Binding is null ? "+" : "Reserved",
                Foreground = new SolidColorBrush(Color.FromRgb(155, 160, 175)),
                FontSize = entry.Binding is null ? 42 : 18,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            });
        }

        if (index < 10)
        {
            previewContainer.Children.Add(new Border
            {
                Background = SelectedBrush,
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(6),
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock
                {
                    Text = index == 9 ? "0" : (index + 1).ToString(),
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                },
            });
        }

        var identity = entry.Window?.Descriptor.ProcessName ??
            entry.Binding?.ProcessName ?? "Empty slot";
        var title = entry.Window?.DisplayTitle ??
            (entry.Binding is null ? "Available" : "Waiting for application");
        var content = new StackPanel();
        content.Children.Add(previewContainer);
        content.Children.Add(new TextBlock
        {
            Text = identity,
            Foreground = Brushes.White,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(2, 8, 2, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        content.Children.Add(new TextBlock
        {
            Text = title,
            Foreground = new SolidColorBrush(Color.FromRgb(185, 188, 199)),
            Margin = new Thickness(2, 3, 2, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = title,
        });

        var card = new Border
        {
            Width = 174,
            Height = 178,
            Margin = new Thickness(4),
            Padding = new Thickness(7),
            CornerRadius = new CornerRadius(11),
            Background = entry.Window is null ? EmptyBrush : CardBrush,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(3),
            Child = content,
            Tag = index,
            AllowDrop = true,
            Cursor = Cursors.Hand,
        };
        card.MouseLeftButtonDown += CardMouseLeftButtonDown;
        card.MouseLeftButtonUp += CardMouseLeftButtonUp;
        card.MouseMove += CardMouseMove;
        card.DragOver += CardDragOver;
        card.Drop += CardDrop;
        _cards[index] = card;
        return card;
    }

    private void CardMouseLeftButtonDown(object sender, MouseButtonEventArgs eventArgs)
    {
        _dragStart = eventArgs.GetPosition(this);
        _dragIndex = (int)((Border)sender).Tag;
        SelectRequested?.Invoke(_dragIndex);
        if (eventArgs.ClickCount == 2)
            ActivateRequested?.Invoke(_dragIndex);
    }

    private void CardMouseLeftButtonUp(object sender, MouseButtonEventArgs eventArgs)
    {
        _dragStart = null;
        _dragIndex = -1;
    }

    private void CardMouseMove(object sender, MouseEventArgs eventArgs)
    {
        if (_dragStart is null || eventArgs.LeftButton != MouseButtonState.Pressed || _dragIndex < 0)
            return;
        var current = eventArgs.GetPosition(this);
        if (Math.Abs(current.X - _dragStart.Value.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(current.Y - _dragStart.Value.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        DragDrop.DoDragDrop((Border)sender, _dragIndex, DragDropEffects.Move);
        _dragStart = null;
        _dragIndex = -1;
    }

    private static void CardDragOver(object sender, DragEventArgs eventArgs)
    {
        eventArgs.Effects = eventArgs.Data.GetDataPresent(typeof(int))
            ? DragDropEffects.Move
            : DragDropEffects.None;
        eventArgs.Handled = true;
    }

    private void CardDrop(object sender, DragEventArgs eventArgs)
    {
        if (eventArgs.Data.GetData(typeof(int)) is not int from)
            return;
        var to = (int)((Border)sender).Tag;
        if (from != to)
            SwapRequested?.Invoke(from, to);
    }

    private async void RefreshPreviews()
    {
        if (_previewRefreshRunning)
            return;

        var requests = _entries
            .Where(entry => entry.Window is not null && _previews.ContainsKey(entry.Index))
            .Select(entry => (entry.Index, entry.Window!.Handle))
            .ToList();
        if (requests.Count == 0)
            return;

        _previewRefreshRunning = true;
        try
        {
            var captures = await Task.WhenAll(requests.Select(async request =>
            {
                var image = await Task.Run(() =>
                    Services.WindowPreview.Capture(request.Handle, 144, 96));
                return (request.Index, request.Handle, Image: image);
            }));

            foreach (var capture in captures)
            {
                var entryIsCurrent = capture.Index < _entries.Count &&
                    _entries[capture.Index].Window?.Handle == capture.Handle;
                if (entryIsCurrent && _previews.TryGetValue(capture.Index, out var image))
                    image.Source = capture.Image;
            }
        }
        catch
        {
            // Preview failures must not affect keyboard switching.
        }
        finally
        {
            _previewRefreshRunning = false;
        }
    }

    private void PlaceOnForegroundMonitor(IntPtr foregroundWindow)
    {
        UpdateLayout();
        var area = Forms.Screen.FromHandle(foregroundWindow).WorkingArea;
        var source = PresentationSource.FromVisual(this);
        var scaleX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1d;
        var scaleY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1d;
        Left = area.Left * scaleX + Math.Max(0, (area.Width * scaleX - ActualWidth) / 2);
        Top = area.Top * scaleY + Math.Max(0, (area.Height * scaleY - ActualHeight) / 2);
        MaxWidth = Math.Max(400, area.Width * scaleX - 40);
    }
}
