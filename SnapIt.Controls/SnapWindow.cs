using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using SnapIt.Common;
using SnapIt.Common.Contracts;
using SnapIt.Common.Entities;
using SnapIt.Common.Extensions;
using SnapIt.Common.Graphics;
using SnapIt.Services.Contracts;

namespace SnapIt.Controls;

public class SnapWindow : Window, IWindow
{
    private readonly ISettingService settingService;
    private readonly IWinApiService winApiService;
    private SnapArea currentArea;
    private SnapOverlay currentOverlay;
    private Rectangle cachedSnapRect = Rectangle.Empty;
    private bool animate = false;

    public SnapScreen Screen { get; set; }
    public List<Rectangle> SnapAreaBoundries { get; set; }
    public Dictionary<int, Rectangle> SnapAreaRectangles { get; set; }
    public Dpi Dpi { get; set; }

    public SnapWindow(
        ISettingService settingService,
        IWinApiService winApiService,
        SnapScreen screen)
    {
        this.settingService = settingService;
        this.winApiService = winApiService;

        Screen = screen;

        if (!Dev.IsTopmostDisabled)
        {
            Topmost = true;
        }

        AllowsTransparency = true;
        Background = new SolidColorBrush(Colors.Transparent);
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Width = screen.DesignSize.Width;
        Height = screen.DesignSize.Height;
        Left = screen.DesignSize.Left;
        Top = screen.DesignSize.Top;
        WindowState = WindowState.Normal;
        WindowStyle = WindowStyle.None;

        Dpi = new Dpi()
        {
            X = (float)(100 / (screen.ScaleFactor * 100)),
            Y = (float)(100 / (screen.ScaleFactor * 100))
        };

        animate = settingService.Settings.MouseHoverAnimation;
    }

    public new void Show()
    {
        base.Show();
    }

    public bool EnsureBounds()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == nint.Zero)
        {
            return false;
        }

        int targetLeft = (int)Screen.WorkingArea.Left;
        int targetTop = (int)Screen.WorkingArea.Top;
        int targetWidth = (int)Screen.WorkingArea.Width;
        int targetHeight = (int)Screen.WorkingArea.Height;

        if (PInvoke.User32.GetWindowRect(hwnd, out PInvoke.RECT currentRect))
        {
            int currentWidth = currentRect.right - currentRect.left;
            int currentHeight = currentRect.bottom - currentRect.top;

            if (Math.Abs(currentRect.left - targetLeft) <= 1 &&
                Math.Abs(currentRect.top - targetTop) <= 1 &&
                Math.Abs(currentWidth - targetWidth) <= 1 &&
                Math.Abs(currentHeight - targetHeight) <= 1)
            {
                return false;
            }
        }

        // Two-step SetWindowPos (move then resize) handles cross-DPI monitor transitions accurately
        PInvoke.User32.SetWindowPos(
            hwnd,
            PInvoke.User32.SpecialWindowHandles.HWND_TOP,
            targetLeft,
            targetTop,
            0,
            0,
            PInvoke.User32.SetWindowPosFlags.SWP_NOSIZE |
            PInvoke.User32.SetWindowPosFlags.SWP_NOACTIVATE |
            PInvoke.User32.SetWindowPosFlags.SWP_NOZORDER);

        PInvoke.User32.SetWindowPos(
            hwnd,
            PInvoke.User32.SpecialWindowHandles.HWND_TOP,
            0,
            0,
            targetWidth,
            targetHeight,
            PInvoke.User32.SetWindowPosFlags.SWP_NOMOVE |
            PInvoke.User32.SetWindowPosFlags.SWP_NOACTIVATE |
            PInvoke.User32.SetWindowPosFlags.SWP_NOZORDER);

        return true;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var wih = new WindowInteropHelper(this);
        var activeWindow = new ActiveWindow
        {
            Handle = wih.Handle
        };

        winApiService.MoveWindow(activeWindow,
            (int)Screen.WorkingArea.Left,
            (int)Screen.WorkingArea.Top,
            (int)Screen.WorkingArea.Width,
            (int)Screen.WorkingArea.Height);
    }

    public void ApplyLayout()
    {
        var snapControl = new SnapControl
        {
            Theme = settingService.Settings.Theme,
            Layout = Screen.Layout
        };

        Content = snapControl;
    }

    public void GenerateSnapAreaBoundries()
    {
        cachedSnapRect = Rectangle.Empty;
        SnapAreaBoundries = [];
        SnapAreaRectangles = [];

        var snapControl = Content as SnapControl;
        var snapAreas = snapControl.FindChildren<SnapArea>();
        var snapOverlays = snapControl.FindChildren<SnapOverlay>();

        foreach (var snapOverlay in snapOverlays)
        {
            SnapAreaRectangles.Add(snapOverlay.AreaNumber, snapOverlay.ScreenSnapArea(Dpi));
        }

        foreach (var snapArea in snapAreas)
        {
            var rectangle = snapArea.ScreenSnapArea(Dpi);

            SnapAreaRectangles.Add(snapArea.AreaNumber, rectangle);
            SnapAreaBoundries.Add(rectangle);
        }

        SnapAreaBoundries = SnapAreaBoundries.OrderBy(i => i.X).ThenBy(i => i.Y).ToList();
    }

    public new void Hide()
    {
        currentArea?.NormalStyle(false);
        currentOverlay?.NormalStyle();
        currentArea = null;
        currentOverlay = null;
        cachedSnapRect = Rectangle.Empty;
        base.Hide();
    }

    public Rectangle SelectElementWithPoint(int x, int y)
    {
        if (IsVisible)
        {
            var Point2Window = PointFromScreen(new System.Windows.Point(x, y));

            var element = InputHitTest(Point2Window);

            DependencyObject dependencyObject = null;
            if (element != null && element is DependencyObject)
            {
                dependencyObject = ((DependencyObject)element).FindParent<SnapArea>();
                if (dependencyObject == null)
                {
                    dependencyObject = ((DependencyObject)element).FindParent<SnapOverlay>();
                }
            }

            if (dependencyObject is SnapArea && currentArea?.Name != ((SnapArea)dependencyObject).Name)
            {
                currentArea?.NormalStyle(animate);
                currentOverlay?.NormalStyle();
            }
            else if (dependencyObject is not SnapArea)
            {
                currentArea?.NormalStyle(animate);
            }

            if (dependencyObject is SnapOverlay && currentOverlay?.Name != ((SnapOverlay)dependencyObject).Name)
            {
                currentArea?.NormalStyle(animate);
                currentOverlay?.NormalStyle();
            }
            else if (dependencyObject is not SnapOverlay)
            {
                currentOverlay?.NormalStyle();
            }

            if (dependencyObject != null)
            {
                if (dependencyObject is SnapArea)
                {
                    var snapArea = (SnapArea)dependencyObject;

                    if (currentArea == null || currentArea.Name != snapArea.Name)
                    {
                        snapArea.OnHoverStyle(animate);
                        currentArea = snapArea;
                        currentOverlay = null;
                        cachedSnapRect = snapArea.ScreenSnapArea(Dpi);
                    }

                    return cachedSnapRect.GetRectangle();
                }

                if (dependencyObject is SnapOverlay)
                {
                    var snapOverlay = (SnapOverlay)dependencyObject;

                    if (currentOverlay == null || currentOverlay.Name != snapOverlay.Name)
                    {
                        snapOverlay.OnHoverStyle(animate);
                        currentArea = null;
                        currentOverlay = snapOverlay;
                        cachedSnapRect = snapOverlay.ScreenSnapArea(Dpi);
                    }

                    return cachedSnapRect.GetRectangle();
                }
            }
            else
            {
                currentArea = null;
                currentOverlay = null;
                cachedSnapRect = Rectangle.Empty;
            }
        }

        return Rectangle.Empty;
    }
}