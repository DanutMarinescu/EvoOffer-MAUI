namespace EvoOffer.UI.Components;

public partial class OfferFooter : Grid
{
    public OfferFooter() => InitializeComponent();

    public event EventHandler? FirstColumnsRequested;
    public event EventHandler? LastColumnsRequested;

    public bool ShowColumnNavigation
    {
        get => ColumnNavigation.IsVisible;
        set => ColumnNavigation.IsVisible = value;
    }

    private void OnFirstColumnsClicked(object? sender, EventArgs e) => FirstColumnsRequested?.Invoke(this, e);

    private void OnLastColumnsClicked(object? sender, EventArgs e) => LastColumnsRequested?.Invoke(this, e);
}
