using System.Windows;
using SnapIt.Common.Entities;
using SnapIt.Common.Extensions;

namespace SnapIt.Controls;

public class SnapEngine
{
    public const double SNAP_THRESHOLD = 8;
    public const double SHIFT_SNAP_THRESHOLD = 14;

    private List<double> snapLinesX = [];
    private List<double> snapLinesY = [];
    private List<double> snapCentersX = [];
    private List<double> snapCentersY = [];

    public void BuildSnapLines(SnapControl snapControl, bool includeOverlays = true, SnapOverlayEditor? excludeOverlay = null)
    {
        snapLinesX = [];
        snapLinesY = [];
        snapCentersX = [];
        snapCentersY = [];

        var gridWidth = snapControl.MainGrid.ActualWidth;
        var gridHeight = snapControl.MainGrid.ActualHeight;

        if (gridWidth <= 0 || gridHeight <= 0) return;

        snapLinesX.Add(0);
        snapLinesX.Add(gridWidth);
        snapLinesY.Add(0);
        snapLinesY.Add(gridHeight);

        snapCentersX.Add(gridWidth / 2);
        snapCentersY.Add(gridHeight / 2);

        if (!includeOverlays) return;

        foreach (var border in snapControl.FindChildren<SnapBorder>().Where(b => b.IsDraggable))
        {
            if (border.SplitDirection == SplitDirection.Vertical)
            {
                var lineX = border.Margin.Left + SnapBorder.THICKNESSHALF;
                snapLinesX.Add(lineX);
                snapCentersX.Add(lineX);
            }
            else
            {
                var lineY = border.Margin.Top + SnapBorder.THICKNESSHALF;
                snapLinesY.Add(lineY);
                snapCentersY.Add(lineY);
            }
        }

        foreach (var area in snapControl.FindChildren<SnapAreaEditor>())
        {
            var left = area.Margin.Left;
            var right = left + area.Width;
            var top = area.Margin.Top;
            var bottom = top + area.Height;
            var centerX = (left + right) / 2;
            var centerY = (top + bottom) / 2;

            snapLinesX.Add(left);
            snapLinesX.Add(right);
            snapLinesY.Add(top);
            snapLinesY.Add(bottom);

            snapCentersX.Add(centerX);
            snapCentersY.Add(centerY);

            snapCentersX.Add(left);
            snapCentersX.Add(right);
            snapCentersY.Add(top);
            snapCentersY.Add(bottom);
        }

        foreach (var overlay in snapControl.MainOverlay.Children.OfType<SnapOverlayEditor>())
        {
            if (overlay == excludeOverlay) continue;

            var left = overlay.Margin.Left;
            var right = left + overlay.Width;
            var top = overlay.Margin.Top;
            var bottom = top + overlay.Height;

            if (overlay.Width > 0 && overlay.Height > 0)
            {
                snapLinesX.Add(left);
                snapLinesX.Add(right);
                snapLinesY.Add(top);
                snapLinesY.Add(bottom);

                snapCentersX.Add((left + right) / 2);
                snapCentersY.Add((top + bottom) / 2);
            }
        }
    }

    public double SnapValue(double value, List<double> snapLines, double threshold = SNAP_THRESHOLD)
    {
        double best = value;
        double bestDist = threshold;

        foreach (var line in snapLines)
        {
            double dist = Math.Abs(value - line);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = line;
            }
        }

        return best;
    }

    public (double x, double y, double w, double h) SnapRect(double x, double y, double w, double h, double threshold = SNAP_THRESHOLD)
    {
        var snappedLeft = SnapValue(x, snapLinesX, threshold);
        var snappedTop = SnapValue(y, snapLinesY, threshold);
        var snappedRight = SnapValue(x + w, snapLinesX, threshold);
        var snappedBottom = SnapValue(y + h, snapLinesY, threshold);

        return (
            snappedLeft,
            snappedTop,
            snappedRight - snappedLeft,
            snappedBottom - snappedTop
        );
    }

    public (double x, double y, double w, double h) SnapMoveEdges(double x, double y, double w, double h, double threshold = SHIFT_SNAP_THRESHOLD)
    {
        double snappedX = x;
        double snappedLeft = SnapValue(x, snapLinesX, threshold);
        double snappedRight = SnapValue(x + w, snapLinesX, threshold);
        double leftDist = Math.Abs(snappedLeft - x);
        double rightDist = Math.Abs(snappedRight - (x + w));

        bool leftSnapped = snappedLeft != x;
        bool rightSnapped = snappedRight != x + w;
        if (leftSnapped && (!rightSnapped || leftDist <= rightDist))
        {
            snappedX = snappedLeft;
        }
        else if (rightSnapped)
        {
            snappedX = snappedRight - w;
        }

        double snappedY = y;
        double snappedTop = SnapValue(y, snapLinesY, threshold);
        double snappedBottom = SnapValue(y + h, snapLinesY, threshold);
        double topDist = Math.Abs(snappedTop - y);
        double bottomDist = Math.Abs(snappedBottom - (y + h));

        bool topSnapped = snappedTop != y;
        bool bottomSnapped = snappedBottom != y + h;
        if (topSnapped && (!bottomSnapped || topDist <= bottomDist))
        {
            snappedY = snappedTop;
        }
        else if (bottomSnapped)
        {
            snappedY = snappedBottom - h;
        }

        return (snappedX, snappedY, w, h);
    }

    public (double x, double y) SnapCenter(double cx, double cy, double threshold = SNAP_THRESHOLD)
    {
        return (SnapValue(cx, snapCentersX, threshold), SnapValue(cy, snapCentersY, threshold));
    }

    public (double x, double y, double w, double h) SnapRectCenter(double x, double y, double w, double h, double threshold = SNAP_THRESHOLD)
    {
        var centerX = x + w / 2;
        var centerY = y + h / 2;

        var (snappedCX, snappedCY) = SnapCenter(centerX, centerY, threshold);

        return (
            snappedCX - w / 2,
            snappedCY - h / 2,
            w,
            h
        );
    }
}
