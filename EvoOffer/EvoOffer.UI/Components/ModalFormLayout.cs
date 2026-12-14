namespace EvoOffer.UI.Components;

/// <summary>Shared layout and accessible heading for the app's modal forms.</summary>
internal sealed class ModalFormLayout : VerticalStackLayout
{
    public ModalFormLayout(string heading)
    {
        Padding = 32;
        Spacing = 16;
        MaximumWidthRequest = 640;
        HorizontalOptions = LayoutOptions.Fill;

        var title = new Label { Text = heading, FontSize = 28, FontAttributes = FontAttributes.Bold };
        SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
        Children.Add(title);
    }
}
