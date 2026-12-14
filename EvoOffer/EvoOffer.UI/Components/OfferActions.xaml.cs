namespace EvoOffer.UI.Components;

public partial class OfferActions : Border
{
    public OfferActions() => InitializeComponent();

    public event EventHandler? GenerateRequested;
    public event EventHandler? AddServiceRequested;
    public event EventHandler? DiscountRequested;
    public event EventHandler? ExitRequested;

    public void SetGenerating(bool generating)
    {
        GenerateButton.IsEnabled = !generating;
        GenerateButton.SetDynamicResource(Button.TextProperty, generating ? "Generating" : "GenerateOffer");
    }

    public void UpdateLayout(bool sidebar, bool compact)
    {
        Padding = sidebar ? 20 : 10;
        if (sidebar)
        {
            ActionsLayout.ColumnDefinitions.Clear();
            ActionsLayout.RowDefinitions =
            [
                new() { Height = 76 }, new() { Height = 56 }, new() { Height = 56 },
                new() { Height = 56 }, new() { Height = 56 }, new() { Height = GridLength.Star }
            ];
        }
        else if (compact)
        {
            ActionsLayout.RowDefinitions = [new() { Height = 48 }, new() { Height = 48 }];
            ActionsLayout.ColumnDefinitions =
            [
                new() { Width = GridLength.Star }, new() { Width = GridLength.Star }, new() { Width = GridLength.Star }
            ];
        }
        else
        {
            ActionsLayout.RowDefinitions = [new() { Height = 48 }];
            ActionsLayout.ColumnDefinitions =
            [
                new() { Width = new GridLength(1.5, GridUnitType.Star) },
                new() { Width = new GridLength(1.4, GridUnitType.Star) },
                new() { Width = GridLength.Star },
                new() { Width = new GridLength(0.9, GridUnitType.Star) },
                new() { Width = new GridLength(0.7, GridUnitType.Star) }
            ];
        }
        var columns = Math.Max(1, ActionsLayout.ColumnDefinitions.Count);
        Button[] buttons = [GenerateButton, AddServiceButton, DiscountButton, ResetButton, ExitButton];
        for (var index = 0; index < buttons.Length; index++)
        {
            Grid.SetRow(buttons[index], index / columns);
            Grid.SetColumn(buttons[index], index % columns);
        }
    }

    private void OnGenerateClicked(object? sender, EventArgs e) => GenerateRequested?.Invoke(this, e);
    private void OnAddServiceClicked(object? sender, EventArgs e) => AddServiceRequested?.Invoke(this, e);
    private void OnOfferDiscountClicked(object? sender, EventArgs e) => DiscountRequested?.Invoke(this, e);
    private void OnExitClicked(object? sender, EventArgs e) => ExitRequested?.Invoke(this, e);
}
