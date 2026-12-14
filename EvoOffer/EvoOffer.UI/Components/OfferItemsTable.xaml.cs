using System.Collections.Specialized;
using EvoOffer.Models;
using EvoOffer.ViewModels;

namespace EvoOffer.UI.Components;

public partial class OfferItemsTable : Border
{
    private const double MinimumTableWidth = 1640;
    private INotifyCollectionChanged? _observedItems;

    public OfferItemsTable()
    {
        InitializeComponent();
        Loaded += (_, _) => ObserveItems((BindingContext as MainViewModel)?.Items);
        Unloaded += (_, _) => ObserveItems(null);
        BindingContextChanged += (_, _) =>
        {
            if (IsLoaded)
                ObserveItems((BindingContext as MainViewModel)?.Items);
        };
    }

    public event EventHandler<OfferLineItem>? DiscountRequested;
    public event EventHandler<bool>? OverflowChanged;

    private void ObserveItems(INotifyCollectionChanged? items)
    {
        if (ReferenceEquals(items, _observedItems))
            return;
        if (_observedItems is not null)
            _observedItems.CollectionChanged -= OnItemsChanged;
        _observedItems = items;
        if (items is not null)
            items.CollectionChanged += OnItemsChanged;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems?[0] is OfferLineItem item)
            Dispatcher.Dispatch(() => ItemsTable.ScrollTo(item, position: ScrollToPosition.End, animate: false));
    }

    private void OnTableFrameSizeChanged(object? sender, EventArgs e)
    {
        // Defer until the native layout pass has arranged the viewport.
        Dispatcher.Dispatch(UpdateTableViewport);
    }

    private void UpdateTableViewport()
    {
        var viewportWidth = Width - 2;
        var viewportHeight = Height - 2;
        if (!double.IsFinite(viewportWidth) || !double.IsFinite(viewportHeight)
            || viewportWidth <= 0 || viewportHeight <= 0)
            return;

        TableContent.WidthRequest = Math.Max(MinimumTableWidth, viewportWidth);
        TableContent.HeightRequest = viewportHeight;
        ((IView)this).InvalidateMeasure();
        OverflowChanged?.Invoke(this, viewportWidth < MinimumTableWidth);
    }

    public Task ScrollToFirstColumnAsync() => TableViewport.ScrollToAsync(0, 0, true);

    public async Task ScrollToLastColumnAsync()
    {
#if MACCATALYST || IOS
        if (TableViewport.Handler?.PlatformView is UIKit.UIScrollView nativeScroll)
        {
            // UIKit's bounds preserve the viewport size when Catalyst scales its native frame.
            nativeScroll.LayoutIfNeeded();
            var end = Math.Max(0, nativeScroll.ContentSize.Width - nativeScroll.Bounds.Width);
            nativeScroll.SetContentOffset(new CoreGraphics.CGPoint(end, 0), true);
            return;
        }
#endif
        await TableViewport.ScrollToAsync(Math.Max(0, TableViewport.ContentSize.Width - TableViewport.Width), 0, true);
    }

    private void OnItemDiscountClicked(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: OfferLineItem item })
            DiscountRequested?.Invoke(this, item);
    }

    private void OnDeleteItemClicked(object? sender, EventArgs e)
    {
        if (BindingContext is MainViewModel viewModel && sender is BindableObject { BindingContext: OfferLineItem item })
            viewModel.DeleteCommand.Execute(item);
    }
}
