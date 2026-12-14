namespace EvoOffer.UI.Components;

public partial class ItemComposer : Grid
{
    private bool _compact;

    public ItemComposer() => InitializeComponent();

    public void SetCompact(bool compact)
    {
        if (_compact == compact)
            return;
        _compact = compact;
        if (compact)
        {
            ColumnDefinitions = [new() { Width = GridLength.Star }, new() { Width = GridLength.Star }];
            RowDefinitions = [new() { Height = GridLength.Auto }, new() { Height = GridLength.Auto }];
        }
        else
        {
            ColumnDefinitions =
            [
                new() { Width = new GridLength(1.1, GridUnitType.Star) },
                new() { Width = new GridLength(1.15, GridUnitType.Star) },
                new() { Width = 152 }, new() { Width = 184 }
            ];
            RowDefinitions = [new() { Height = GridLength.Auto }];
        }
        Grid.SetRow((BindableObject)QuantityField, compact ? 1 : 0);
        Grid.SetColumn((BindableObject)QuantityField, compact ? 0 : 2);
        Grid.SetRow((BindableObject)AddButton, compact ? 1 : 0);
        Grid.SetColumn((BindableObject)AddButton, compact ? 1 : 3);
    }
}
