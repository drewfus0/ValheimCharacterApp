using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace ValheimCharacterApp.Controls;

/// <summary>
/// High-performance virtualizing wrap panel with uniform cell dimensions and container recycling.
/// Only realizes items within the active ScrollViewer viewport (plus overscan rows), eliminating
/// multi-second UI freezes on large card collections.
/// </summary>
public sealed class VirtualizingWrapPanel : VirtualizingPanel
{
    public static readonly StyledProperty<double> ItemWidthProperty =
        AvaloniaProperty.Register<VirtualizingWrapPanel, double>(nameof(ItemWidth), 320.0);

    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<VirtualizingWrapPanel, double>(nameof(ItemHeight), 92.0);

    public static readonly StyledProperty<double> HorizontalSpacingProperty =
        AvaloniaProperty.Register<VirtualizingWrapPanel, double>(nameof(HorizontalSpacing), 10.0);

    public static readonly StyledProperty<double> VerticalSpacingProperty =
        AvaloniaProperty.Register<VirtualizingWrapPanel, double>(nameof(VerticalSpacing), 10.0);

    public static readonly StyledProperty<int> OverscanRowsProperty =
        AvaloniaProperty.Register<VirtualizingWrapPanel, int>(nameof(OverscanRows), 2);

    private const int MaxRecyclePoolSize = 48;
    private static readonly object DefaultRecycleKey = new();

    private readonly Dictionary<int, Control> _realizedContainers = new();
    private readonly Dictionary<Control, int> _containerToIndex = new();
    private readonly Dictionary<Control, object> _containerRecycleKeys = new();
    private readonly Dictionary<object, Stack<Control>> _recyclePools = new();
    private readonly List<int> _recycleBuffer = new();

    private Rect _viewport;
    private bool _hasViewport;
    private int _lastCols = -1;
    private int _firstRealizedIndex = -1;
    private int _lastRealizedIndex = -1;

    static VirtualizingWrapPanel()
    {
        AffectsMeasure<VirtualizingWrapPanel>(
            ItemWidthProperty,
            ItemHeightProperty,
            HorizontalSpacingProperty,
            VerticalSpacingProperty,
            OverscanRowsProperty);
    }

    public VirtualizingWrapPanel()
    {
        EffectiveViewportChanged += OnEffectiveViewportChanged;
    }

    public double ItemWidth
    {
        get => GetValue(ItemWidthProperty);
        set => SetValue(ItemWidthProperty, value);
    }

    public double ItemHeight
    {
        get => GetValue(ItemHeightProperty);
        set => SetValue(ItemHeightProperty, value);
    }

    public double HorizontalSpacing
    {
        get => GetValue(HorizontalSpacingProperty);
        set => SetValue(HorizontalSpacingProperty, value);
    }

    public double VerticalSpacing
    {
        get => GetValue(VerticalSpacingProperty);
        set => SetValue(VerticalSpacingProperty, value);
    }

    public int OverscanRows
    {
        get => GetValue(OverscanRowsProperty);
        set => SetValue(OverscanRowsProperty, value);
    }

    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        var vp = e.EffectiveViewport;
        bool hadViewport = _hasViewport;
        _viewport = vp;
        _hasViewport = vp.Width > 0 || vp.Height > 0;

        int itemCount = Items.Count;
        if (itemCount == 0)
        {
            if (_realizedContainers.Count > 0)
            {
                InvalidateMeasure();
            }
            return;
        }

        double width = Bounds.Width > 0 ? Bounds.Width : vp.Width;
        if (width <= 0 || double.IsInfinity(width) || double.IsNaN(width))
        {
            InvalidateMeasure();
            return;
        }

        var (cols, _, _, firstIndex, lastIndex) = ComputeLayoutRange(width, itemCount);
        if (!hadViewport ||
            cols != _lastCols ||
            firstIndex != _firstRealizedIndex ||
            lastIndex != _lastRealizedIndex)
        {
            InvalidateMeasure();
        }
    }

    protected override void OnItemsControlChanged(ItemsControl? oldValue)
    {
        base.OnItemsControlChanged(oldValue);

        _realizedContainers.Clear();
        _containerToIndex.Clear();
        _containerRecycleKeys.Clear();
        _recyclePools.Clear();
        _firstRealizedIndex = -1;
        _lastRealizedIndex = -1;
        _lastCols = -1;

        if (Children.Count > 0)
        {
            RemoveInternalChildRange(0, Children.Count);
        }
    }

    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(items, e);
        RecycleAllRealized();
        _firstRealizedIndex = -1;
        _lastRealizedIndex = -1;
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var items = Items;
        int itemCount = items.Count;
        if (ItemContainerGenerator == null || itemCount == 0)
        {
            RecycleAllRealized();
            _lastCols = 1;
            _firstRealizedIndex = -1;
            _lastRealizedIndex = -1;
            return default;
        }

        double width = availableSize.Width;
        if (double.IsInfinity(width) || double.IsNaN(width) || width <= 0)
        {
            width = _hasViewport && _viewport.Width > 0 ? _viewport.Width : Math.Max(1.0, ItemWidth);
        }

        var (cols, _, totalHeight, firstIndex, lastIndex) = ComputeLayoutRange(width, itemCount);

        // Recycle containers outside [firstIndex .. lastIndex]
        if (_realizedContainers.Count > 0)
        {
            _recycleBuffer.Clear();
            foreach (var kvp in _realizedContainers)
            {
                if (kvp.Key < firstIndex || kvp.Key > lastIndex)
                {
                    _recycleBuffer.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _recycleBuffer.Count; i++)
            {
                int idx = _recycleBuffer[i];
                if (_realizedContainers.Remove(idx, out var container))
                {
                    RecycleContainer(container);
                }
            }
        }

        // Realize and measure visible range
        if (firstIndex >= 0 && lastIndex >= firstIndex)
        {
            var cellSize = new Size(Math.Max(1.0, ItemWidth), Math.Max(1.0, ItemHeight));
            for (int i = firstIndex; i <= lastIndex; i++)
            {
                var container = GetOrCreateContainer(items, i);
                container.Measure(cellSize);
            }
        }

        _lastCols = cols;
        _firstRealizedIndex = firstIndex;
        _lastRealizedIndex = lastIndex;

        double desiredWidth = double.IsInfinity(availableSize.Width)
            ? cols * (ItemWidth + HorizontalSpacing) - HorizontalSpacing
            : availableSize.Width;

        return new Size(Math.Max(0.0, desiredWidth), totalHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_realizedContainers.Count == 0)
        {
            return finalSize;
        }

        int actualCols = ComputeColumns(finalSize.Width);
        if (_lastCols > 0 && actualCols != _lastCols)
        {
            // Scrollbar visibility changed available width across a column threshold; re-measure cleanly
            InvalidateMeasure();
        }

        int cols = Math.Max(1, _lastCols > 0 ? _lastCols : actualCols);
        double cellW = Math.Max(1.0, ItemWidth);
        double cellH = Math.Max(1.0, ItemHeight);
        double stepX = cellW + HorizontalSpacing;
        double stepY = cellH + VerticalSpacing;

        foreach (var kvp in _realizedContainers)
        {
            int index = kvp.Key;
            int row = index / cols;
            int col = index % cols;
            kvp.Value.Arrange(new Rect(col * stepX, row * stepY, cellW, cellH));
        }

        return finalSize;
    }

    private int ComputeColumns(double availableWidth)
    {
        if (double.IsInfinity(availableWidth) || double.IsNaN(availableWidth) || availableWidth <= 0)
        {
            return 1;
        }

        double cellW = Math.Max(1.0, ItemWidth);
        double stepX = cellW + HorizontalSpacing;
        return Math.Max(1, (int)Math.Floor((availableWidth + HorizontalSpacing + 0.5) / stepX));
    }

    private (int Cols, int TotalRows, double TotalHeight, int FirstIndex, int LastIndex) ComputeLayoutRange(
        double availableWidth,
        int itemCount)
    {
        int cols = ComputeColumns(availableWidth);
        double cellH = Math.Max(1.0, ItemHeight);
        double stepY = cellH + VerticalSpacing;

        int totalRows = (itemCount + cols - 1) / cols;
        double totalHeight = totalRows > 0 ? totalRows * stepY - VerticalSpacing : 0.0;

        double vpHeight = _hasViewport && _viewport.Height > 0 && !double.IsInfinity(_viewport.Height)
            ? _viewport.Height
            : 560.0;

        double rawTop = _hasViewport && !double.IsInfinity(_viewport.Top) && !double.IsNaN(_viewport.Top)
            ? _viewport.Top
            : 0.0;

        double maxTop = Math.Max(0.0, totalHeight - vpHeight);
        double vpTop = Math.Clamp(rawTop, 0.0, maxTop);
        double vpBottom = vpTop + vpHeight;

        int overscan = _hasViewport ? Math.Max(0, OverscanRows) : 0;
        int firstRow = Math.Max(0, (int)Math.Floor(vpTop / stepY) - overscan);
        int lastRow = Math.Min(totalRows - 1, (int)Math.Floor(Math.Max(0.0, vpBottom - 0.001) / stepY) + overscan);

        int firstIndex = firstRow * cols;
        int lastIndex = Math.Min(itemCount - 1, (lastRow + 1) * cols - 1);

        if (firstIndex > lastIndex)
        {
            return (cols, totalRows, totalHeight, -1, -1);
        }

        return (cols, totalRows, totalHeight, firstIndex, lastIndex);
    }

    private Control GetOrCreateContainer(IReadOnlyList<object?> items, int index)
    {
        if (_realizedContainers.TryGetValue(index, out var existing))
        {
            return existing;
        }

        var item = items[index];
        var generator = ItemContainerGenerator!;
        Control container;

        if (generator.NeedsContainer(item, index, out var recycleKey))
        {
            var key = recycleKey ?? DefaultRecycleKey;
            if (_recyclePools.TryGetValue(key, out var pool) && pool.Count > 0)
            {
                container = pool.Pop();
                container.IsVisible = true;
            }
            else
            {
                container = generator.CreateContainer(item, index, recycleKey);
                _containerRecycleKeys[container] = key;
                AddInternalChild(container);
            }

            generator.PrepareItemContainer(container, item, index);
            _realizedContainers[index] = container;
            _containerToIndex[container] = index;
            generator.ItemContainerPrepared(container, item, index);
        }
        else
        {
            container = (Control)item!;
            container.IsVisible = true;
            if (container.Parent == null)
            {
                AddInternalChild(container);
            }

            _realizedContainers[index] = container;
            _containerToIndex[container] = index;
        }

        return container;
    }

    private void RecycleContainer(Control container)
    {
        if (_containerRecycleKeys.TryGetValue(container, out var key))
        {
            _containerToIndex.Remove(container);
            container.IsVisible = false;

            if (!_recyclePools.TryGetValue(key, out var pool))
            {
                pool = new Stack<Control>();
                _recyclePools[key] = pool;
            }

            if (pool.Count < MaxRecyclePoolSize)
            {
                // Keep templated visual child intact in pool so rebinding updates DataContext in place
                pool.Push(container);
            }
            else
            {
                ItemContainerGenerator?.ClearItemContainer(container);
                _containerRecycleKeys.Remove(container);
                RemoveInternalChild(container);
            }
        }
        else
        {
            _containerToIndex.Remove(container);
            RemoveInternalChild(container);
        }
    }

    private void RecycleAllRealized()
    {
        if (_realizedContainers.Count == 0) return;

        foreach (var kvp in _realizedContainers)
        {
            RecycleContainer(kvp.Value);
        }

        _realizedContainers.Clear();
    }

    protected override Control? ContainerFromIndex(int index)
    {
        return _realizedContainers.TryGetValue(index, out var container) ? container : null;
    }

    protected override int IndexFromContainer(Control container)
    {
        return _containerToIndex.TryGetValue(container, out int index) ? index : -1;
    }

    protected override IEnumerable<Control> GetRealizedContainers()
    {
        return _realizedContainers.Values;
    }

    protected override Control? ScrollIntoView(int index)
    {
        int count = Items.Count;
        if (index < 0 || index >= count) return null;

        int cols = Math.Max(1, _lastCols > 0 ? _lastCols : ComputeColumns(Bounds.Width));
        double cellW = Math.Max(1.0, ItemWidth);
        double cellH = Math.Max(1.0, ItemHeight);
        int row = index / cols;
        int col = index % cols;

        var rect = new Rect(
            col * (cellW + HorizontalSpacing),
            row * (cellH + VerticalSpacing),
            cellW,
            cellH);

        this.BringIntoView(rect);
        return ContainerFromIndex(index);
    }

    protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        int count = Items.Count;
        if (count == 0) return null;

        int cols = Math.Max(1, _lastCols);
        int current = from is Control c ? IndexFromContainer(c) : -1;

        int target = direction switch
        {
            NavigationDirection.First => 0,
            NavigationDirection.Last => count - 1,
            NavigationDirection.Left => current > 0 ? current - 1 : (wrap ? count - 1 : -1),
            NavigationDirection.Right => current >= 0 && current < count - 1 ? current + 1 : (wrap ? 0 : -1),
            NavigationDirection.Up => current >= cols ? current - cols : -1,
            NavigationDirection.Down => current >= 0 && current + cols < count ? current + cols : -1,
            _ => -1
        };

        if (target < 0 || target >= count) return null;
        return ScrollIntoView(target) as IInputElement;
    }
}
