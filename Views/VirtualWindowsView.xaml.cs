using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using DdoLauncher.Models;
using DdoLauncher.Services;
using DdoLauncher.ViewModels;
using Rectangle = System.Windows.Shapes.Rectangle;
using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;
using Point = System.Windows.Point;
using Cursors = System.Windows.Input.Cursors;

namespace DdoLauncher.Views;

public partial class VirtualWindowsView : UserControl
{
    private MainViewModel? _main;
    private VirtualWindowsViewModel? _vm;
    private List<MonitorDisplay> _monitors = new();

    private double _scale = 1.0;
    private int _virtualMinX, _virtualMinY;
    private const double CanvasPad = 60;
    private bool _isRendering;

    private readonly Dictionary<IntPtr, WindowCanvasElements> _windowElements = new();

    private sealed class WindowCanvasElements
    {
        public Border Border { get; set; } = null!;
        public Thumb ResizeThumb { get; set; } = null!;
        public TextBlock Label { get; set; } = null!;
    }

    public VirtualWindowsView()
    {
        InitializeComponent();
        if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
            return;
        _main = Application.Current.MainWindow?.DataContext as MainViewModel;
        if (_main != null)
            DataContext = new VirtualWindowsViewModel(_main);
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _main = Application.Current.MainWindow?.DataContext as MainViewModel;
        _vm = DataContext as VirtualWindowsViewModel;
        if (_main == null || _vm == null) return;
        PopulateMonitorCombo();
        _vm.RefreshWindows();
        RenderCanvas();
        _vm.Windows.CollectionChanged += (_, _) => RenderCanvas();
        LayoutCanvas.SizeChanged += (_, _) => RenderCanvas();
    }

    private void PopulateMonitorCombo()
    {
        MonitorCombo.Items.Clear();
        var monitors = GetMain().WinMgr.GetMonitors();
        for (int i = 0; i < monitors.Count; i++)
        {
            var m = monitors[i];
            var item = new ComboBoxItem
            {
                Content = $"Monitor {i + 1}  ({m.WorkWidth}x{m.WorkHeight}){(m.IsPrimary ? "  [Primary]" : "")}",
                Tag = i,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xF0)),
                Background = new SolidColorBrush(Color.FromRgb(0x0D, 0x0D, 0x14))
            };
            MonitorCombo.Items.Add(item);
        }
        if (MonitorCombo.Items.Count > 0)
            MonitorCombo.SelectedIndex = 0;
    }

    private int SelectedMonitorIndex =>
        MonitorCombo.SelectedItem is ComboBoxItem cbi ? (int)cbi.Tag : 0;

    private MainViewModel GetMain()
    {
        _main ??= Application.Current.MainWindow?.DataContext as MainViewModel;
        return _main!;
    }

    private void RenderCanvas()
    {
        if (_isRendering) return;
        _isRendering = true;
        try
        {
        var canvas = LayoutCanvas;
        canvas.Children.Clear();
        _windowElements.Clear();

        var main = GetMain();
        var vm = _vm;
        if (main == null || vm == null || !vm.HasWindows) return;

        _monitors = main.WinMgr.GetMonitors();
        if (_monitors.Count == 0) return;

        _virtualMinX = _monitors.Min(m => m.WorkLeft);
        _virtualMinY = _monitors.Min(m => m.WorkTop);
        int virtualMaxX = _monitors.Max(m => m.WorkLeft + m.WorkWidth);
        int virtualMaxY = _monitors.Max(m => m.WorkTop + m.WorkHeight);

        double virtualW = virtualMaxX - _virtualMinX;
        double virtualH = virtualMaxY - _virtualMinY;

        double viewW = Math.Max(CanvasScroll.ViewportWidth - CanvasPad, 400);
        double viewH = Math.Max(CanvasScroll.ViewportHeight - CanvasPad, 300);

        _scale = Math.Min(viewW / virtualW, viewH / virtualH);
        _scale = Math.Clamp(_scale, 0.1, 2.0);

        canvas.Width = virtualW * _scale + CanvasPad * 2;
        canvas.Height = virtualH * _scale + CanvasPad * 2;

        // Draw monitors
        foreach (var m in _monitors)
        {
            double mx = (m.WorkLeft - _virtualMinX) * _scale + CanvasPad;
            double my = (m.WorkTop - _virtualMinY) * _scale + CanvasPad;
            double mw = m.WorkWidth * _scale;
            double mh = m.WorkHeight * _scale;

            var rect = new Rectangle
            {
                Width = mw, Height = mh,
                Fill = new SolidColorBrush(Color.FromArgb(25, 255, 255, 255)),
                Stroke = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)),
                StrokeThickness = 1
            };
            Canvas.SetLeft(rect, mx); Canvas.SetTop(rect, my);
            canvas.Children.Add(rect);

            var nameText = new TextBlock
            {
                Text = m.IsPrimary ? $"Monitor {m.Index + 1} (Primary)" : $"Monitor {m.Index + 1}",
                Foreground = new SolidColorBrush(Color.FromArgb(120, 200, 200, 200)),
                FontSize = 11
            };
            Canvas.SetLeft(nameText, mx + 4); Canvas.SetTop(nameText, my + 4);
            canvas.Children.Add(nameText);

            var resText = new TextBlock
            {
                Text = $"{m.WorkWidth}x{m.WorkHeight}",
                Foreground = new SolidColorBrush(Color.FromArgb(80, 200, 200, 200)),
                FontSize = 10
            };
            Canvas.SetLeft(resText, mx + 4); Canvas.SetTop(resText, my + 20);
            canvas.Children.Add(resText);
        }

        // Draw windows
        var windowsSorted = vm.Windows.ToList();
        for (int idx = 0; idx < windowsSorted.Count; idx++)
        {
            var w = windowsSorted[idx];
            int number = idx + 1;

            double wx = (w.X - _virtualMinX) * _scale + CanvasPad;
            double wy = (w.Y - _virtualMinY) * _scale + CanvasPad;
            double ww = Math.Max(w.Width * _scale, 30);
            double wh = Math.Max(w.Height * _scale, 20);

            var neonBrush = new SolidColorBrush(Color.FromArgb(200, 0, 229, 255));
            var neonFill = new SolidColorBrush(Color.FromArgb(100, 0, 229, 255));
            var pinkBrush = new SolidColorBrush(Color.FromArgb(200, 255, 45, 120));

            var border = new Border
            {
                Width = ww, Height = wh,
                Background = neonFill,
                BorderBrush = neonBrush,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(4),
                Cursor = Cursors.SizeAll,
                Tag = w.Handle,
                ToolTip = $"Window {number} | PID: {w.ProcessId} | {w.Width}x{w.Height} @ {w.X},{w.Y}"
            };
            Canvas.SetLeft(border, wx); Canvas.SetTop(border, wy);

            // --- Drag ---
            Point dragStart = default;
            int dragOrigX = 0, dragOrigY = 0;
            bool dragging = false;

            border.MouseLeftButtonDown += (s, e) =>
            {
                if (s is not Border b || b.Tag is not IntPtr h) return;
                dragging = true;
                dragStart = e.GetPosition(LayoutCanvas);
                dragOrigX = w.X;
                dragOrigY = w.Y;
                b.CaptureMouse();
                b.BorderBrush = pinkBrush;
            };
            border.MouseMove += (s, e) =>
            {
                if (!dragging || s is not Border b || b.Tag is not IntPtr h) return;
                try
                {
                    var pos = e.GetPosition(LayoutCanvas);
                    double dx = (pos.X - dragStart.X) / _scale;
                    double dy = (pos.Y - dragStart.Y) / _scale;
                    int newX = dragOrigX + (int)dx;
                    int newY = dragOrigY + (int)dy;
                    main.WinMgr.MoveWindow(h, newX, newY, w.Width, w.Height);
                    w.X = newX;
                    w.Y = newY;
                    UpdateWindowPosition(w);
                }
                catch { }
            };
            border.MouseLeftButtonUp += (s, e) =>
            {
                if (!dragging || s is not Border b) return;
                dragging = false;
                b.ReleaseMouseCapture();
                b.BorderBrush = neonBrush;
            };

            canvas.Children.Add(border);

            // Number badge overlay (top-left corner)
            var badge = new Border
            {
                Width = 24, Height = 24,
                Background = new SolidColorBrush(Color.FromArgb(220, 255, 45, 120)),
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(0),
                Child = new TextBlock
                {
                    Text = number.ToString(),
                    Foreground = Brushes.White,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Canvas.SetLeft(badge, wx - 6); Canvas.SetTop(badge, wy - 6);
            canvas.Children.Add(badge);

            // Size label
            var label = new TextBlock
            {
                Text = $"{w.Width}x{w.Height}",
                Foreground = Brushes.White,
                FontSize = 9,
                Margin = new Thickness(4, 2, 0, 0)
            };
            Canvas.SetLeft(label, wx + 4); Canvas.SetTop(label, wy + 22);
            canvas.Children.Add(label);

            // Resize handle
            var resizeThumb = new Thumb
            {
                Width = 14, Height = 14,
                Cursor = Cursors.SizeNWSE,
                Tag = w.Handle
            };
            resizeThumb.Template = CreateResizeThumbTemplate();
            resizeThumb.ApplyTemplate();

            Canvas.SetLeft(resizeThumb, wx + ww - 14);
            Canvas.SetTop(resizeThumb, wy + wh - 14);

            resizeThumb.DragDelta += (_, e) =>
            {
                try
                {
                    int newW = Math.Max(100, w.Width + (int)(e.HorizontalChange / _scale));
                    int newH = Math.Max(60, w.Height + (int)(e.VerticalChange / _scale));
                    main.WinMgr.MoveWindow(w.Handle, w.X, w.Y, newW, newH);
                    w.Width = newW;
                    w.Height = newH;
                    UpdateWindowPosition(w);
                }
                catch { }
            };

            canvas.Children.Add(resizeThumb);

            _windowElements[w.Handle] = new WindowCanvasElements
            {
                Border = border,
                ResizeThumb = resizeThumb,
                Label = label
            };
        }
        }
        finally { _isRendering = false; }
    }

    private void AutoTile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var vm = _vm;
            if (vm == null) return;
            var windows = GetMain().WinMgr.EnumerateDdoWindows();
            if (windows.Count == 0) return;
            int monitorIdx = SelectedMonitorIndex;
            GetMain().WinMgr.AutoTileSlaves(monitorIdx, windows);
            vm.RefreshWindows();
            RenderCanvas();
        }
        catch { }
    }

    private void CaptureLayout_Click(object sender, RoutedEventArgs e)
    {
        try { _vm?.CaptureLayoutCommand.Execute(null); }
        catch { }
    }

    private void ApplyLayout_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _vm?.ApplyLayoutCommand.Execute(null);
            RenderCanvas();
        }
        catch { }
    }

    private void UpdateWindowPosition(DetectedWindow w)
    {
        if (!_windowElements.TryGetValue(w.Handle, out var e)) return;

        double wx = (w.X - _virtualMinX) * _scale + CanvasPad;
        double wy = (w.Y - _virtualMinY) * _scale + CanvasPad;
        double ww = Math.Max(w.Width * _scale, 30);
        double wh = Math.Max(w.Height * _scale, 20);

        Canvas.SetLeft(e.Border, wx); Canvas.SetTop(e.Border, wy);
        e.Border.Width = ww; e.Border.Height = wh;
        e.Border.ToolTip = $"{w.Width}x{w.Height} @ {w.X},{w.Y}";

        Canvas.SetLeft(e.Label, wx + 4); Canvas.SetTop(e.Label, wy + 22);
        e.Label.Text = $"{w.Width}x{w.Height}";

        Canvas.SetLeft(e.ResizeThumb, wx + ww - 14);
        Canvas.SetTop(e.ResizeThumb, wy + wh - 14);
    }

    private static ControlTemplate CreateResizeThumbTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(200, 255, 45, 120)));
        border.SetValue(Border.BorderBrushProperty, Brushes.White);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(2));
        return new ControlTemplate(typeof(Thumb)) { VisualTree = border };
    }
}
