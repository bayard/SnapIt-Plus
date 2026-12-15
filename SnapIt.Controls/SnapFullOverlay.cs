using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using SnapIt.Common.Entities;
using SnapIt.Common.Extensions;
using SnapIt.Common.Graphics;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace SnapIt.Controls;

public class SnapFullOverlay : Control
{
    public SnapControl? SnapControl { get; set; }

    public LayoutOverlay LayoutOverlay { get; internal set; }

    public SnapAreaTheme Theme
    {
        get => (SnapAreaTheme)GetValue(ThemeProperty);
        set => SetValue(ThemeProperty, value);
    }

    public static readonly DependencyProperty ThemeProperty
     = DependencyProperty.Register("Theme", typeof(SnapAreaTheme), typeof(SnapFullOverlay),
       new FrameworkPropertyMetadata()
       {
           BindsTwoWayByDefault = true,
           PropertyChangedCallback = new PropertyChangedCallback(ThemePropertyChanged)
       });

    private static void ThemePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var snapOverlayEditor = (SnapFullOverlay)d;
        snapOverlayEditor.Theme = (SnapAreaTheme)e.NewValue;
    }

    public SnapFullOverlay(SnapAreaTheme theme)
    {
        Theme = theme;
    }

    public void SetPos(Point point, Size size)
    {
        Margin = new Thickness(point.X, point.Y, 0, 0);

        Width = size.Width;
        Height = size.Height;
    }

    public void NormalStyle()
    {
        Visibility = Visibility.Hidden;
    }

    public void OnHoverStyle(bool animate = true)
    {
        DoubleAnimation animation = new DoubleAnimation
        {
            From = 0,
            To = Theme.Opacity,
            Duration = new Duration(TimeSpan.FromMilliseconds(160))
        };

        var overlay = this.FindChild<Grid>("Overlay");
        if (overlay != null)
        {
            Visibility = Visibility.Visible;

            if (animate)
            {
                overlay.BeginAnimation(OpacityProperty, animation);
            }
            else
            {
                overlay.Opacity = Theme.Opacity;
            }
        }
    }

    public Rectangle ScreenSnapArea(Dpi dpi)
    {
        if (SnapControl != null)
        {
            var ctlOrigin = SnapControl.PointToScreen(new Point(0, 0));
            var ctlFar = SnapControl.PointToScreen(new Point(SnapControl.ActualWidth, SnapControl.ActualHeight));

            double ctlPhysicalW = ctlFar.X - ctlOrigin.X;
            double ctlPhysicalH = ctlFar.Y - ctlOrigin.Y;
            double ctlW = SnapControl.ActualWidth;
            double ctlH = SnapControl.ActualHeight;

            if (ctlPhysicalW <= 0 || ctlPhysicalH <= 0 || ctlW <= 0 || ctlH <= 0)
                return new Rectangle(0, 0, 0, 0, dpi);

            double w = ActualWidth > 0 ? ActualWidth : Width;
            double h = ActualHeight > 0 ? ActualHeight : Height;
            if (double.IsNaN(w) || double.IsNaN(h) || w <= 0 || h <= 0)
                return new Rectangle(0, 0, 0, 0, dpi);

            int left = (int)(ctlOrigin.X + (Margin.Left / ctlW) * ctlPhysicalW);
            int top = (int)(ctlOrigin.Y + (Margin.Top / ctlH) * ctlPhysicalH);
            int right = (int)(ctlOrigin.X + ((Margin.Left + w) / ctlW) * ctlPhysicalW);
            int bottom = (int)(ctlOrigin.Y + ((Margin.Top + h) / ctlH) * ctlPhysicalH);

            return new Rectangle(left, top, right, bottom, dpi);
        }

        var topLeft = PointToScreen(new Point(0, 0));

        var bottomRight = PointToScreen(new Point(ActualWidth, ActualHeight));

        return new Rectangle(
           (int)topLeft.X,
           (int)topLeft.Y,
           (int)bottomRight.X,
           (int)bottomRight.Y,
           dpi);
    }
}