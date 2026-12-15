using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SnapIt.Common.Entities;
using SnapIt.Common.Extensions;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace SnapIt.Controls;

public partial class SnapOverlayEditor : UserControl
{
    private const double GAP = 14;

    private static readonly SolidColorBrush[] OverlayPalette =
    [
        CreateFrozenBrush(0x00, 0xB4, 0xD8), // Cyan
        CreateFrozenBrush(0xFF, 0x9F, 0x1C), // Orange
        CreateFrozenBrush(0x2E, 0xC4, 0xB6), // Emerald
        CreateFrozenBrush(0xE0, 0x40, 0xFB), // Magenta
        CreateFrozenBrush(0xFF, 0x59, 0x5E), // Coral
        CreateFrozenBrush(0xFF, 0xD1, 0x66), // Gold
        CreateFrozenBrush(0x4E, 0xA8, 0xDE), // Sky
        CreateFrozenBrush(0x8A, 0xC9, 0x26), // Lime
    ];

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private Point _lastPointInContiner;
    private ResizeHitType _mouseHitType = ResizeHitType.None;
    private FrameworkElement selectedElement = null;
    private FrameworkElement _lockedElement = null;
    private SnapEngine? _dragSnapEngine;
    private bool _isActiveOverlay;

    public int OverlayIndex { get; private set; } = 1;

    public Brush AccentBrush
    {
        get => (Brush)GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    public static readonly DependencyProperty AccentBrushProperty = DependencyProperty.Register(
        nameof(AccentBrush), typeof(Brush), typeof(SnapOverlayEditor),
        new PropertyMetadata(OverlayPalette[0]));

    public SnapControl SnapControl { get; }

    public LayoutOverlay LayoutOverlay { get; internal set; }

    public bool ShowMiniOverlay
    {
        get => (bool)GetValue(ShowMiniOverlayProperty);
        set => SetValue(ShowMiniOverlayProperty, value);
    }

    public static readonly DependencyProperty ShowMiniOverlayProperty = DependencyProperty.Register(nameof(ShowMiniOverlay),
        typeof(bool), typeof(SnapOverlayEditor), new PropertyMetadata(ShowMiniOverlayPropertyChanged));

    private static void ShowMiniOverlayPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var snapOverlayEditor = (SnapOverlayEditor)d;
        snapOverlayEditor.ShowMiniOverlay = (bool)e.NewValue;

        if (snapOverlayEditor.ShowMiniOverlay)
        {
            snapOverlayEditor.RemoveButton.Visibility = Visibility.Collapsed;
            snapOverlayEditor.FullOverlay.Visibility = Visibility.Hidden;
            snapOverlayEditor.MiniOverlay.Visibility = Visibility.Visible;
        }
        else
        {
            snapOverlayEditor.RemoveButton.Visibility = Visibility.Visible;
            snapOverlayEditor.FullOverlay.Visibility = Visibility.Visible;
            snapOverlayEditor.MiniOverlay.Visibility = Visibility.Hidden;
        }
    }

    public SnapAreaTheme Theme
    {
        get => (SnapAreaTheme)GetValue(ThemeProperty);
        set => SetValue(ThemeProperty, value);
    }

    public static readonly DependencyProperty ThemeProperty
     = DependencyProperty.Register("Theme", typeof(SnapAreaTheme), typeof(SnapOverlayEditor),
       new FrameworkPropertyMetadata()
       {
           BindsTwoWayByDefault = true,
           PropertyChangedCallback = new PropertyChangedCallback(ThemePropertyChanged)
       });

    private static void ThemePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var snapOverlayEditor = (SnapOverlayEditor)d;
        snapOverlayEditor.Theme = (SnapAreaTheme)e.NewValue;

        if (snapOverlayEditor.Theme != null)
        {
            snapOverlayEditor.Overlay.Opacity = snapOverlayEditor.Theme.Opacity;
            snapOverlayEditor.MiniOverlay.Background = snapOverlayEditor.Theme.OverlayBrush;
            snapOverlayEditor.FullOverlay.Background = snapOverlayEditor.Theme.OverlayBrush;
            snapOverlayEditor.MiniOverlayBorder.BorderThickness = new Thickness(Math.Max(3, snapOverlayEditor.Theme.BorderThickness));
            snapOverlayEditor.FullOverlayBorder.BorderThickness = new Thickness(4);
        }
    }

    public string PositionX
    {
        get => (string)GetValue(PositionXProperty);
        set => SetValue(PositionXProperty, value);
    }

    public static readonly DependencyProperty PositionXProperty = DependencyProperty.Register(nameof(PositionX),
        typeof(string), typeof(SnapOverlayEditor), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public string PositionY
    {
        get => (string)GetValue(PositionYProperty);
        set => SetValue(PositionYProperty, value);
    }

    public static readonly DependencyProperty PositionYProperty = DependencyProperty.Register(nameof(PositionY),
        typeof(string), typeof(SnapOverlayEditor), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public string PositionWidth
    {
        get => (string)GetValue(PositionWidthProperty);
        set => SetValue(PositionWidthProperty, value);
    }

    public static readonly DependencyProperty PositionWidthProperty = DependencyProperty.Register(nameof(PositionWidth),
        typeof(string), typeof(SnapOverlayEditor), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public string PositionHeight
    {
        get => (string)GetValue(PositionHeightProperty);
        set => SetValue(PositionHeightProperty, value);
    }

    public static readonly DependencyProperty PositionHeightProperty = DependencyProperty.Register(nameof(PositionHeight),
        typeof(string), typeof(SnapOverlayEditor), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public SnapOverlayEditor(SnapControl snapControl, SnapAreaTheme theme)
    {
        InitializeComponent();

        SnapControl = snapControl;
        Theme = theme;

        MiniOverlay.SizeChanged += MiniOverlay_SizeChanged;

        ShowMiniOverlay = false;
        RemoveButton.Visibility = Visibility.Visible;
        FullOverlay.Visibility = Visibility.Visible;
        MiniOverlay.Visibility = Visibility.Hidden;

        DesignPanel.Visibility = Visibility.Hidden;
        OutlineBorder.Visibility = Visibility.Hidden;
        PositionGrid.Visibility = Visibility.Hidden;

        SetAccent(1);
        SetActiveVisualState(false);
    }

    public void SetAccent(int index)
    {
        OverlayIndex = Math.Max(1, index);
        AccentBrush = OverlayPalette[(OverlayIndex - 1) % OverlayPalette.Length];
        FullBadgeText.Text = $"#{OverlayIndex}";
        MiniBadgeText.Text = $"#{OverlayIndex}";
    }

    public void SetActiveVisualState(bool isActive)
    {
        _isActiveOverlay = isActive;
        FullHandles.Opacity = isActive ? 1.0 : 0.45;
        MiniHandles.Opacity = isActive ? 1.0 : 0.45;
        FullOverlayBorder.BorderThickness = new Thickness(isActive ? 4 : 2.5);
        MiniOverlayBorder.BorderThickness = new Thickness(isActive ? 4 : 2.5);

        if (!isActive)
        {
            UnlockElement();
        }
    }

    public void SetPreviewHighlight(bool isHighlighted)
    {
        if (_isActiveOverlay) return;
        OutlineBorder.Visibility = isHighlighted ? Visibility.Visible : Visibility.Hidden;
        FullHandles.Opacity = isHighlighted ? 0.9 : 0.45;
        MiniHandles.Opacity = isHighlighted ? 0.9 : 0.45;
    }

    public void ActivateAndFocus()
    {
        SnapControl.BringOverlayToFront(this);
        _lockedElement = ShowMiniOverlay ? MiniOverlay : this;
        selectedElement = _lockedElement;
        DesignPanel.Visibility = Visibility.Visible;
        OutlineBorder.Visibility = Visibility.Visible;
        ResetDesignPanelButtons();
        ShowPositionGridForElement(_lockedElement);
        Focus();
    }

    public bool ContainsPointInActiveArea(Point pointInSnapControl)
    {
        if (ShowMiniOverlay)
        {
            var left = Margin.Left + MiniOverlay.Margin.Left;
            var top = Margin.Top + MiniOverlay.Margin.Top;
            var width = MiniOverlay.Width;
            var height = MiniOverlay.Height;
            return pointInSnapControl.X >= left && pointInSnapControl.X <= left + width &&
                   pointInSnapControl.Y >= top && pointInSnapControl.Y <= top + height;
        }

        return pointInSnapControl.X >= Margin.Left && pointInSnapControl.X <= Margin.Left + Width &&
               pointInSnapControl.Y >= Margin.Top && pointInSnapControl.Y <= Margin.Top + Height;
    }

    private static bool TryParseHandleTag(object? tag, out ResizeHitType hitType)
    {
        if (tag is string s)
        {
            switch (s)
            {
                case "UL": hitType = ResizeHitType.UL; return true;
                case "UR": hitType = ResizeHitType.UR; return true;
                case "LL": hitType = ResizeHitType.LL; return true;
                case "LR": hitType = ResizeHitType.LR; return true;
                case "T": hitType = ResizeHitType.T; return true;
                case "B": hitType = ResizeHitType.B; return true;
                case "L": hitType = ResizeHitType.L; return true;
                case "R": hitType = ResizeHitType.R; return true;
            }
        }

        hitType = ResizeHitType.None;
        return false;
    }

    private void MiniOverlay_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var iconFactor = 0.6;
        var size = MergedIcon.FontSize = MergedIcon.Width = MergedIcon.Height = Math.Min(MiniOverlay.Width, MiniOverlay.Height) * iconFactor;
    }

    public LayoutOverlay GetOverlay()
    {
        return new LayoutOverlay
        {
            Point = new SnapIt.Common.Graphics.Point((float)Margin.Left, (float)Margin.Top),
            Size = new SnapIt.Common.Graphics.Size((float)Width, (float)Height),
            MiniOverlay = new LayoutOverlay
            {
                Point = new SnapIt.Common.Graphics.Point((float)(Margin.Left + MiniOverlay.Margin.Left), (float)(Margin.Top + MiniOverlay.Margin.Top)),
                Size = new SnapIt.Common.Graphics.Size((float)MiniOverlay.Width, (float)MiniOverlay.Height)
            }
        };
    }

    public void ResetDesignPanelButtons()
    {
        if (ShowMiniOverlay)
        {
            DesignPanel.Margin = new Thickness(
                MiniOverlay.Margin.Left + MiniOverlay.Width - DesignPanel.ActualWidth - 20,
                MiniOverlay.Margin.Top + 20,
                0, 0);
        }
        else
        {
            DesignPanel.Margin = new Thickness(
                Width / 2 - DesignPanel.ActualWidth / 2,
                Height / 2 - DesignPanel.ActualHeight / 2,
                0, 0);
        }
    }

    public void SetPos(FrameworkElement element, Point point, Size size)
    {
        element.Margin = new Thickness(point.X, point.Y, 0, 0);

        element.Width = size.Width;
        element.Height = size.Height;
    }

    public void SetPos(Point point, Size size)
    {
        SetPos(this, point, size);
    }

    public void SetPos(Point point, Size size, LayoutOverlay miniOverlay)
    {
        SetPos(this, point, size);

        if (miniOverlay != null)
        {
            SetPos(MiniOverlay, miniOverlay.Point.Convert(), miniOverlay.Size.Convert());
        }
        else
        {
            var factor = 0.3;
            MiniOverlay.Width = Width * factor;
            MiniOverlay.Height = Height * factor;

            MiniOverlay.Margin = new Thickness(
                Width / 2 - MiniOverlay.Width / 2,
                Height / 2 - MiniOverlay.Height / 2,
                0, 0);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Escape && _lockedElement != null)
        {
            UnlockElement();
            e.Handled = true;
        }
    }

    private void UnlockElement()
    {
        _lockedElement = null;
        selectedElement = null;
        DesignPanel.Visibility = Visibility.Hidden;
        OutlineBorder.Visibility = Visibility.Hidden;
        PositionGrid.Visibility = Visibility.Hidden;
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);

        if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
        {
            SnapControl.CycleOverlayAtPoint(Mouse.GetPosition(SnapControl), this);
            e.Handled = true;
            return;
        }

        SnapControl.BringOverlayToFront(this);

        var hitElement = InputHitTest(Mouse.GetPosition(this)) as FrameworkElement;
        ResizeHitType handleHitType = ResizeHitType.None;
        bool isHandleHit = hitElement != null && TryParseHandleTag(hitElement.Tag, out handleHitType);

        if (isHandleHit || (hitElement != null && (hitElement.Name == "MiniOverlayBorder" || hitElement.Name == "FullOverlayBorder")))
        {
            _lockedElement = ShowMiniOverlay ? MiniOverlay : this;
            selectedElement = _lockedElement;
            ShowPositionGridForElement(_lockedElement);
        }
        else if (hitElement != null && (hitElement.Name == "MiniOverlay" || hitElement.Name == "FullOverlay"))
        {
            _lockedElement = ShowMiniOverlay ? MiniOverlay : this;
            selectedElement = _lockedElement;
        }
        else if (_lockedElement != null)
        {
            UnlockElement();
            return;
        }

        if (selectedElement == null)
        {
            return;
        }

        _mouseHitType = isHandleHit
            ? handleHitType
            : SetHitType(selectedElement, Mouse.GetPosition(selectedElement));
        SetMouseCursor();

        _lastPointInContiner = Mouse.GetPosition(SnapControl);

        if (_mouseHitType == ResizeHitType.None) { return; }

        _dragSnapEngine = new SnapEngine();
        _dragSnapEngine.BuildSnapLines(SnapControl, includeOverlays: true, excludeOverlay: this);

        Focus();
        CaptureMouse();

        MiniOverlayBorder.Background = Theme.HighlightBrush;
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);

        _dragSnapEngine = null;
        ReleaseMouseCapture();

        MiniOverlayBorder.Background = Theme.OverlayBrush;

        SnapControl.GenerateSnapOverlays();
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);

        ResetDesignPanelButtons();
        ShowPositionGridForElement(_lockedElement ?? selectedElement);
    }

    private void ShowPositionGridForElement(FrameworkElement element)
    {
        if (element == null) return;

        PositionGrid.Visibility = Visibility.Visible;

        if (PositionGrid.IsKeyboardFocusWithin) return;

        if (element.Name == "MiniOverlay")
        {
            PositionX = (Margin.Left + MiniOverlay.Margin.Left + MiniOverlay.Width / 2).ToString("0.00");
            PositionY = (Margin.Top + MiniOverlay.Margin.Top + MiniOverlay.Height / 2).ToString("0.00");
            PositionWidth = MiniOverlay.Width.ToString("0.00");
            PositionHeight = MiniOverlay.Height.ToString("0.00");
        }
        else if (element.Name == "MiniOverlayBorder")
        {
            PositionX = (Margin.Left + MiniOverlay.Margin.Left + MiniOverlay.Width / 2).ToString("0.00");
            PositionY = (Margin.Top + MiniOverlay.Margin.Top + MiniOverlay.Height / 2).ToString("0.00");
            PositionWidth = MiniOverlay.Width.ToString("0.00");
            PositionHeight = MiniOverlay.Height.ToString("0.00");
        }
        else
        {
            PositionX = (Margin.Left + Width / 2).ToString("0.00");
            PositionY = (Margin.Top + Height / 2).ToString("0.00");
            PositionWidth = Width.ToString("0.00");
            PositionHeight = Height.ToString("0.00");
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        if (_lockedElement == null && !PositionGrid.IsKeyboardFocusWithin)
        {
            DesignPanel.Visibility = Visibility.Hidden;
            OutlineBorder.Visibility = Visibility.Hidden;
            PositionGrid.Visibility = Visibility.Hidden;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        DesignPanel.Visibility = Visibility.Visible;
        OutlineBorder.Visibility = Visibility.Visible;

        if (!IsMouseCaptured)
        {
            var element = InputHitTest(Mouse.GetPosition(this)) as FrameworkElement;

            if (element != null)
            {
                if (_lockedElement != null)
                {
                    selectedElement = _lockedElement;
                }
                else if (ShowMiniOverlay)
                {
                    selectedElement = MiniOverlay;
                }
                else
                {
                    selectedElement = this;
                }
            }

            if (selectedElement != null)
            {
                _mouseHitType = element != null && TryParseHandleTag(element.Tag, out var handleHit)
                    ? handleHit
                    : SetHitType(selectedElement, Mouse.GetPosition(selectedElement));
                SetMouseCursor();
            }

            ResetDesignPanelButtons();
        }
        else
        {
            if (selectedElement == null)
            {
                return;
            }

            var mousePosition = Mouse.GetPosition(SnapControl);
            double offset_x = mousePosition.X - _lastPointInContiner.X;
            double offset_y = mousePosition.Y - _lastPointInContiner.Y;

            double new_x = selectedElement.Margin.Left;
            double new_y = selectedElement.Margin.Top;
            double new_width = selectedElement.Width;
            double new_height = selectedElement.Height;

            switch (_mouseHitType)
            {
                case ResizeHitType.Body:
                    new_x += offset_x;
                    new_y += offset_y;
                    break;

                case ResizeHitType.UL:
                    new_x += offset_x;
                    new_y += offset_y;
                    new_width -= offset_x;
                    new_height -= offset_y;
                    break;

                case ResizeHitType.UR:
                    new_y += offset_y;
                    new_width += offset_x;
                    new_height -= offset_y;
                    break;

                case ResizeHitType.LR:
                    new_width += offset_x;
                    new_height += offset_y;
                    break;

                case ResizeHitType.LL:
                    new_x += offset_x;
                    new_width -= offset_x;
                    new_height += offset_y;
                    break;

                case ResizeHitType.L:
                    new_x += offset_x;
                    new_width -= offset_x;
                    break;

                case ResizeHitType.R:
                    new_width += offset_x;
                    break;

                case ResizeHitType.B:
                    new_height += offset_y;
                    break;

                case ResizeHitType.T:
                    new_y += offset_y;
                    new_height -= offset_y;
                    break;
            }

            if (new_width > 0 && new_height > 0)
            {
                var baseLeft = selectedElement.Margin.Left;
                var baseTop = selectedElement.Margin.Top;
                var baseWidth = selectedElement.Width;
                var baseHeight = selectedElement.Height;

                var point = new Point(new_x, new_y);
                var size = new Size(new_width, new_height);

                bool shiftSnap = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                double snapThreshold = shiftSnap ? SnapEngine.SHIFT_SNAP_THRESHOLD : SnapEngine.SNAP_THRESHOLD;

                if (_dragSnapEngine == null)
                {
                    _dragSnapEngine = new SnapEngine();
                    _dragSnapEngine.BuildSnapLines(SnapControl, includeOverlays: true, excludeOverlay: this);
                }

                if (selectedElement.Name == "MiniOverlay")
                {
                    var miniBaseLeft = selectedElement.Margin.Left;
                    var miniBaseTop = selectedElement.Margin.Top;
                    var miniBaseWidth = selectedElement.Width;
                    var miniBaseHeight = selectedElement.Height;

                    var snapPoint = new Point(Margin.Left + point.X, Margin.Top + point.Y);
                    var snapSize = new Size(size.Width, size.Height);

                    snapPoint.X = Math.Max(Margin.Left, Math.Min(snapPoint.X, Margin.Left + ActualWidth - snapSize.Width));
                    snapPoint.Y = Math.Max(Margin.Top, Math.Min(snapPoint.Y, Margin.Top + ActualHeight - snapSize.Height));
                    snapSize.Width = Math.Min(snapSize.Width, Margin.Left + ActualWidth - snapPoint.X);
                    snapSize.Height = Math.Min(snapSize.Height, Margin.Top + ActualHeight - snapPoint.Y);

                    if (_mouseHitType == ResizeHitType.Body)
                    {
                        (snapPoint.X, snapPoint.Y, snapSize.Width, snapSize.Height) = shiftSnap
                            ? _dragSnapEngine.SnapMoveEdges(snapPoint.X, snapPoint.Y, snapSize.Width, snapSize.Height, snapThreshold)
                            : _dragSnapEngine.SnapRectCenter(snapPoint.X, snapPoint.Y, snapSize.Width, snapSize.Height, snapThreshold);
                    }
                    else
                    {
                        (snapPoint.X, snapPoint.Y, snapSize.Width, snapSize.Height) = _dragSnapEngine.SnapRect(snapPoint.X, snapPoint.Y, snapSize.Width, snapSize.Height, snapThreshold);

                        if (_mouseHitType is ResizeHitType.L or ResizeHitType.UL or ResizeHitType.LL)
                            snapSize.Width = (Margin.Left + miniBaseLeft) + miniBaseWidth - snapPoint.X;
                        if (_mouseHitType is ResizeHitType.T or ResizeHitType.UL or ResizeHitType.UR)
                            snapSize.Height = (Margin.Top + miniBaseTop) + miniBaseHeight - snapPoint.Y;
                    }

                    point.X = snapPoint.X - Margin.Left;
                    point.Y = snapPoint.Y - Margin.Top;
                    size.Width = snapSize.Width;
                    size.Height = snapSize.Height;

                    SetPos(selectedElement, point, size);

                    PositionGrid.Visibility = Visibility.Visible;
                    PositionX = (Margin.Left + MiniOverlay.Margin.Left + MiniOverlay.Width / 2).ToString("0.00");
                    PositionY = (Margin.Top + MiniOverlay.Margin.Top + MiniOverlay.Height / 2).ToString("0.00");
                    PositionWidth = MiniOverlay.Width.ToString("0.00");
                    PositionHeight = MiniOverlay.Height.ToString("0.00");
                }
                else
                {
                    if (offset_x == 0 && offset_y == 0)
                    {
                        return;
                    }

                    ClampToParent(ref point, ref size, SnapControl.MainOverlay.ActualWidth, SnapControl.MainOverlay.ActualHeight);

                    if (_mouseHitType == ResizeHitType.Body)
                    {
                        (point.X, point.Y, size.Width, size.Height) = shiftSnap
                            ? _dragSnapEngine.SnapMoveEdges(point.X, point.Y, size.Width, size.Height, snapThreshold)
                            : _dragSnapEngine.SnapRectCenter(point.X, point.Y, size.Width, size.Height, snapThreshold);
                    }
                    else
                    {
                        (point.X, point.Y, size.Width, size.Height) = _dragSnapEngine.SnapRect(point.X, point.Y, size.Width, size.Height, snapThreshold);

                        if (_mouseHitType is ResizeHitType.L or ResizeHitType.UL or ResizeHitType.LL)
                            size.Width = baseLeft + baseWidth - point.X;
                        if (_mouseHitType is ResizeHitType.T or ResizeHitType.UL or ResizeHitType.UR)
                            size.Height = baseTop + baseHeight - point.Y;
                    }

                    SetPos(point, size);

                    PositionX = (Margin.Left + Width / 2).ToString("0.00");
                    PositionY = (Margin.Top + Height / 2).ToString("0.00");
                    PositionWidth = Width.ToString("0.00");
                    PositionHeight = Height.ToString("0.00");
                }

                ResetDesignPanelButtons();

                _lastPointInContiner = mousePosition;
            }
        }
    }

    private ResizeHitType SetHitType(FrameworkElement element, Point point)
    {
        double left = 0;
        double top = 0;
        double right = left + element.Width;
        double bottom = top + element.Height;
        if (point.X < left) return ResizeHitType.None;
        if (point.X > right) return ResizeHitType.None;
        if (point.Y < top) return ResizeHitType.None;
        if (point.Y > bottom) return ResizeHitType.None;

        if (point.X - left < GAP)
        {
            // Left edge.
            if (point.Y - top < GAP) return ResizeHitType.UL;
            if (bottom - point.Y < GAP) return ResizeHitType.LL;
            return ResizeHitType.L;
        }
        if (right - point.X < GAP)
        {
            // Right edge.
            if (point.Y - top < GAP) return ResizeHitType.UR;
            if (bottom - point.Y < GAP) return ResizeHitType.LR;
            return ResizeHitType.R;
        }
        if (point.Y - top < GAP) return ResizeHitType.T;
        if (bottom - point.Y < GAP) return ResizeHitType.B;
        return ResizeHitType.Body;
    }

    private void SetMouseCursor()
    {
        Cursor desired_cursor = Cursors.Arrow;
        switch (_mouseHitType)
        {
            case ResizeHitType.None:
                desired_cursor = Cursors.Arrow;
                break;

            case ResizeHitType.Body:
                desired_cursor = Cursors.ScrollAll;
                break;

            case ResizeHitType.UL:
            case ResizeHitType.LR:
                desired_cursor = Cursors.SizeNWSE;
                break;

            case ResizeHitType.LL:
            case ResizeHitType.UR:
                desired_cursor = Cursors.SizeNESW;
                break;

            case ResizeHitType.T:
            case ResizeHitType.B:
                desired_cursor = Cursors.SizeNS;
                break;

            case ResizeHitType.L:
            case ResizeHitType.R:
                desired_cursor = Cursors.SizeWE;
                break;
        }

        if (Cursor != desired_cursor)
        {
            Cursor = desired_cursor;
        }
    }

    private void ClampToContainer(ref Point point, ref Size size)
    {
        var parentWidth = SnapControl.MainOverlay.ActualWidth;
        var parentHeight = SnapControl.MainOverlay.ActualHeight;

        if (parentWidth <= 0 || parentHeight <= 0) return;

        point.X = Math.Max(0, Math.Min(point.X, parentWidth - size.Width));
        point.Y = Math.Max(0, Math.Min(point.Y, parentHeight - size.Height));
        size.Width = Math.Min(size.Width, parentWidth - point.X);
        size.Height = Math.Min(size.Height, parentHeight - point.Y);
    }

    private void ClampToParent(ref Point point, ref Size size, double parentWidth, double parentHeight)
    {
        if (parentWidth <= 0 || parentHeight <= 0) return;

        point.X = Math.Max(0, Math.Min(point.X, parentWidth - size.Width));
        point.Y = Math.Max(0, Math.Min(point.Y, parentHeight - size.Height));
        size.Width = Math.Min(size.Width, parentWidth - point.X);
        size.Height = Math.Min(size.Height, parentHeight - point.Y);
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        SnapControl.RemoveOverlay(this);
    }

    private void ToggleOverlay_Click(object sender, RoutedEventArgs e)
    {
        _lockedElement = null;
        selectedElement = null;

        if (ShowMiniOverlay)
        {
            ShowMiniOverlay = false;

            MiniOverlay.Visibility = Visibility.Hidden;
            FullOverlay.Visibility = Visibility.Visible;
            RemoveButton.Visibility = Visibility.Visible;
        }
        else
        {
            ShowMiniOverlay = true;

            RemoveButton.Visibility = Visibility.Collapsed;
            FullOverlay.Visibility = Visibility.Hidden;
            MiniOverlay.Visibility = Visibility.Visible;
        }
    }

    private void SetPosButton_Click(object sender, RoutedEventArgs e)
    {
        if (double.TryParse(PositionX, out var centerX)
            && double.TryParse(PositionY, out var centerY)
            && double.TryParse(PositionWidth, out var positionWidth)
            && double.TryParse(PositionHeight, out var positionHeight))
        {
            if (ShowMiniOverlay)
            {
                var marginLeft = centerX - Margin.Left - positionWidth / 2;
                var marginTop = centerY - Margin.Top - positionHeight / 2;
                SetPos(MiniOverlay, new Point(marginLeft, marginTop), new Size(positionWidth, positionHeight));
            }
            else
            {
                var marginLeft = centerX - positionWidth / 2;
                var marginTop = centerY - positionHeight / 2;
                SetPos(new Point(marginLeft, marginTop), new Size(positionWidth, positionHeight));
            }
            SnapControl.GenerateSnapOverlays();
        }
    }
}