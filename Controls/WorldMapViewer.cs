using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ValheimCharacterApp.Services;

namespace ValheimCharacterApp.Controls;

/// <summary>
/// Interactive Pan & Zoom viewer for the Valheim world map.
/// Supports smooth cursor-centered zoom, dragging/panning,
/// point-picking, and coordinate tracking.
/// </summary>
public sealed class WorldMapViewer : Panel
{
    public static readonly StyledProperty<double> ZoomScaleProperty =
        AvaloniaProperty.Register<WorldMapViewer, double>(nameof(ZoomScale), 1.0);

    public static readonly StyledProperty<double> PanOffsetXProperty =
        AvaloniaProperty.Register<WorldMapViewer, double>(nameof(PanOffsetX), 0.0);

    public static readonly StyledProperty<double> PanOffsetYProperty =
        AvaloniaProperty.Register<WorldMapViewer, double>(nameof(PanOffsetY), 0.0);

    public static readonly StyledProperty<string> HoverCoordinatesProperty =
        AvaloniaProperty.Register<WorldMapViewer, string>(nameof(HoverCoordinates), string.Empty);

    public static readonly StyledProperty<string> ZoomDisplayProperty =
        AvaloniaProperty.Register<WorldMapViewer, string>(nameof(ZoomDisplay), "100%");

    public static readonly StyledProperty<ICommand?> PickPointCommandProperty =
        AvaloniaProperty.Register<WorldMapViewer, ICommand?>(nameof(PickPointCommand));

    public static readonly StyledProperty<ScaleTransform> MarkerScaleTransformProperty =
        AvaloniaProperty.Register<WorldMapViewer, ScaleTransform>(nameof(MarkerScaleTransform));

    public ScaleTransform MarkerScaleTransform
    {
        get => GetValue(MarkerScaleTransformProperty);
        private set => SetValue(MarkerScaleTransformProperty, value);
    }

    public double ZoomScale
    {
        get => GetValue(ZoomScaleProperty);
        set => SetValue(ZoomScaleProperty, value);
    }

    public double PanOffsetX
    {
        get => GetValue(PanOffsetXProperty);
        set => SetValue(PanOffsetXProperty, value);
    }

    public double PanOffsetY
    {
        get => GetValue(PanOffsetYProperty);
        set => SetValue(PanOffsetYProperty, value);
    }

    public string HoverCoordinates
    {
        get => GetValue(HoverCoordinatesProperty);
        set => SetValue(HoverCoordinatesProperty, value);
    }

    public string ZoomDisplay
    {
        get => GetValue(ZoomDisplayProperty);
        set => SetValue(ZoomDisplayProperty, value);
    }

    public ICommand? PickPointCommand
    {
        get => GetValue(PickPointCommandProperty);
        set => SetValue(PickPointCommandProperty, value);
    }

    public const double MinZoom = 0.6;
    public const double MaxZoom = 30.0;
    public const double ContentSize = 1000.0;

    private readonly TransformGroup _transformGroup = new();
    private readonly ScaleTransform _scaleTransform = new(1.0, 1.0);
    private readonly TranslateTransform _translateTransform = new(0.0, 0.0);

    private bool _isPanning;
    private Point _panStartPoint;
    private Point _panStartOffset;
    private Point _clickStartPoint;
    private bool _hasInitializedExtent;
    private Size _lastArrangeSize;

    public event EventHandler<(float X, float Z)>? MapPointClicked;

    public WorldMapViewer()
    {
        ClipToBounds = true;
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Cross);
        MarkerScaleTransform = new ScaleTransform(1.0, 1.0);

        _transformGroup.Children.Add(_scaleTransform);
        _transformGroup.Children.Add(_translateTransform);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // Measure children at fixed virtual coordinate space (1000x1000)
        var contentSize = new Size(ContentSize, ContentSize);
        foreach (var child in Children)
        {
            child.Measure(contentSize);
        }

        return availableSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (finalSize.Width < 10 || finalSize.Height < 10)
        {
            return finalSize;
        }

        if (!_hasInitializedExtent)
        {
            if (finalSize.Width > 50 && finalSize.Height > 50)
            {
                _hasInitializedExtent = true;
                _lastArrangeSize = finalSize;
                ResetView(finalSize.Width, finalSize.Height);
            }
        }
        else if (_lastArrangeSize.Width > 10 && _lastArrangeSize.Height > 10)
        {
            double deltaW = finalSize.Width - _lastArrangeSize.Width;
            double deltaH = finalSize.Height - _lastArrangeSize.Height;
            if (Math.Abs(deltaW) > 0.05 || Math.Abs(deltaH) > 0.05)
            {
                // Preserve the center point on window resize
                PanOffsetX += deltaW / 2.0;
                PanOffsetY += deltaH / 2.0;
                if (_isPanning)
                {
                    _panStartOffset = new Point(_panStartOffset.X + deltaW / 2.0, _panStartOffset.Y + deltaH / 2.0);
                }
                ApplyTransform();
                _lastArrangeSize = finalSize;
            }
        }
        else
        {
            _lastArrangeSize = finalSize;
        }

        var contentRect = new Rect(0, 0, ContentSize, ContentSize);
        foreach (var child in Children)
        {
            child.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
            child.RenderTransform = _transformGroup;
            child.Arrange(contentRect);
        }

        return finalSize;
    }

    public void ResetView(double? viewportWidth = null, double? viewportHeight = null)
    {
        double w = viewportWidth ?? Bounds.Width;
        double h = viewportHeight ?? Bounds.Height;
        if (w <= 0 || h <= 0)
        {
            w = _lastArrangeSize.Width;
            h = _lastArrangeSize.Height;
        }
        if (w <= 0 || h <= 0) return;

        double scale = Math.Min(w / ContentSize, h / ContentSize) * 0.96;
        if (scale <= 0.01) scale = 1.0;

        ZoomScale = scale;
        PanOffsetX = (w - (ContentSize * scale)) / 2.0;
        PanOffsetY = (h - (ContentSize * scale)) / 2.0;
        ApplyTransform();
    }

    public void ZoomIn()
    {
        double w = Bounds.Width > 0 ? Bounds.Width : _lastArrangeSize.Width;
        double h = Bounds.Height > 0 ? Bounds.Height : _lastArrangeSize.Height;
        var center = new Point(w / 2.0, h / 2.0);
        ZoomAt(center, 1.3);
    }

    public void ZoomOut()
    {
        double w = Bounds.Width > 0 ? Bounds.Width : _lastArrangeSize.Width;
        double h = Bounds.Height > 0 ? Bounds.Height : _lastArrangeSize.Height;
        var center = new Point(w / 2.0, h / 2.0);
        ZoomAt(center, 1.0 / 1.3);
    }

    public void CenterOnWorldPoint(float worldX, float worldZ, double? targetZoom = null)
    {
        double w = Bounds.Width > 0 ? Bounds.Width : _lastArrangeSize.Width;
        double h = Bounds.Height > 0 ? Bounds.Height : _lastArrangeSize.Height;
        if (w <= 0 || h <= 0) return;

        double scale = targetZoom ?? Math.Max(ZoomScale, 3.5);
        scale = Math.Clamp(scale, MinZoom, MaxZoom);

        var (normX, normY) = WorldMapRenderer.WorldToNormalized(worldX, worldZ);
        double contentX = normX * ContentSize;
        double contentY = normY * ContentSize;

        // Position contentX, contentY right in the center of the viewport
        ZoomScale = scale;
        PanOffsetX = (w / 2.0) - (contentX * scale);
        PanOffsetY = (h / 2.0) - (contentY * scale);
        ApplyTransform();
    }

    public void ZoomAt(Point screenPoint, double factor)
    {
        double oldScale = ZoomScale;
        double newScale = Math.Clamp(oldScale * factor, MinZoom, MaxZoom);
        if (Math.Abs(newScale - oldScale) < 0.0001) return;

        // Anchor cursor: screenPoint = contentPoint * newScale + newPan
        // Where contentPoint = (screenPoint - oldPan) / oldScale
        PanOffsetX = screenPoint.X - ((screenPoint.X - PanOffsetX) * (newScale / oldScale));
        PanOffsetY = screenPoint.Y - ((screenPoint.Y - PanOffsetY) * (newScale / oldScale));
        ZoomScale = newScale;

        ApplyTransform();
    }

    private void ApplyTransform()
    {
        _scaleTransform.ScaleX = ZoomScale;
        _scaleTransform.ScaleY = ZoomScale;
        _translateTransform.X = PanOffsetX;
        _translateTransform.Y = PanOffsetY;

        if (MarkerScaleTransform != null)
        {
            double inv = ZoomScale > 0 ? 1.0 / ZoomScale : 1.0;
            MarkerScaleTransform.ScaleX = inv;
            MarkerScaleTransform.ScaleY = inv;
        }

        ZoomDisplay = $"{Math.Round(ZoomScale * 100):0}%";
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var mousePos = e.GetPosition(this);
        double factor = e.Delta.Y > 0 ? 1.25 : (1.0 / 1.25);
        ZoomAt(mousePos, factor);
        UpdateHoverCoordinates(mousePos);
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var props = e.GetCurrentPoint(this).Properties;
        if (props.IsLeftButtonPressed || props.IsMiddleButtonPressed || props.IsRightButtonPressed)
        {
            _isPanning = true;
            Cursor = new Cursor(StandardCursorType.SizeAll);
            _panStartPoint = e.GetPosition(this);
            _panStartOffset = new Point(PanOffsetX, PanOffsetY);
            _clickStartPoint = _panStartPoint;
            e.Pointer.Capture(this);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var currentPos = e.GetPosition(this);

        if (_isPanning)
        {
            var delta = currentPos - _panStartPoint;
            PanOffsetX = _panStartOffset.X + delta.X;
            PanOffsetY = _panStartOffset.Y + delta.Y;
            ApplyTransform();
        }

        UpdateHoverCoordinates(currentPos);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_isPanning)
        {
            _isPanning = false;
            Cursor = new Cursor(StandardCursorType.Cross);
            e.Pointer.Capture(null);

            var releasePos = e.GetPosition(this);
            var dist = releasePos - _clickStartPoint;
            if (dist.X * dist.X + dist.Y * dist.Y < 25) // Click threshold (< 5px)
            {
                HandleMapClick(releasePos);
            }
        }
    }

    private void HandleMapClick(Point screenPoint)
    {
        // Convert screen coordinate to content coordinate
        double contentX = (screenPoint.X - PanOffsetX) / ZoomScale;
        double contentY = (screenPoint.Y - PanOffsetY) / ZoomScale;

        var (worldX, worldZ) = WorldMapRenderer.CanvasToWorld(contentX, contentY, ContentSize);

        MapPointClicked?.Invoke(this, (worldX, worldZ));

        if (PickPointCommand != null && PickPointCommand.CanExecute((worldX, worldZ)))
        {
            PickPointCommand.Execute((worldX, worldZ));
        }
    }

    private void UpdateHoverCoordinates(Point screenPoint)
    {
        double contentX = (screenPoint.X - PanOffsetX) / ZoomScale;
        double contentY = (screenPoint.Y - PanOffsetY) / ZoomScale;

        var (worldX, worldZ) = WorldMapRenderer.CanvasToWorld(contentX, contentY, ContentSize);
        float distFromCenter = (float)Math.Sqrt(worldX * worldX + worldZ * worldZ);

        if (distFromCenter <= WorldMapRenderer.WorldRadiusMeters)
        {
            HoverCoordinates = $"X: {worldX:N0}, Z: {worldZ:N0} (Dist: {distFromCenter:N0}m)";
        }
        else
        {
            HoverCoordinates = $"X: {worldX:N0}, Z: {worldZ:N0} (Beyond World Edge)";
        }
    }
}
