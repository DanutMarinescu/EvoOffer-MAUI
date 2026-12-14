namespace EvoOffer.UI.Components;

public partial class WorkspaceHeader : Grid
{
    public WorkspaceHeader() => InitializeComponent();

    public event EventHandler? SettingsRequested;

    public bool SettingsEnabled
    {
        get => SettingsButton.IsEnabled;
        set => SettingsButton.IsEnabled = value;
    }

    public void UpdateLayout(double pageWidth, bool shortWindow, bool compact)
    {
        MinimumHeightRequest = shortWindow ? 48 : compact ? 64 : 82;
        ColumnSpacing = compact ? 16 : 24;
        Subtitle.IsVisible = !shortWindow;
        Heading.FontSize = pageWidth < 1000 ? 27 : 34;
        Subtitle.FontSize = compact ? 16 : 19;
        BrandIcon.WidthRequest = compact ? 46 : 60;
        BrandIcon.HeightRequest = shortWindow ? 42 : compact ? 52 : 64;
    }

    private void OnSettingsClicked(object? sender, EventArgs e) => SettingsRequested?.Invoke(this, e);
}
