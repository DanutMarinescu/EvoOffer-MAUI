namespace EvoOffer.UI.Components;

public partial class ClientDetailsCard : Border
{
    public ClientDetailsCard() => InitializeComponent();

    public void UpdateLayout(bool shortWindow, bool compact)
    {
        Padding = shortWindow ? 12 : compact ? 16 : 20;
        CustomTextLabel.Margin = new Thickness(0, shortWindow ? 8 : 20, 0, 8);
        ClientFields.RowDefinitions[1].Height = shortWindow ? 38 : compact ? 42 : 48;
        ClientFields.RowDefinitions[3].Height = shortWindow ? 56 : compact ? 72 : 104;
    }
}
