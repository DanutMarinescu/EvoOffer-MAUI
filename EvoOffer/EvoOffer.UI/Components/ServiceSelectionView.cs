using EvoOffer.Controls;
using EvoOffer.Models;
using EvoOffer.Services;

namespace EvoOffer.UI.Components;

/// <summary>Selects a service and quantity from the supplied list.</summary>
public sealed class ServiceSelectionView : ScrollView
{
    public string Heading { get; } = LocalizationService.Get("AddServiceToOffer");

    /// <param name="addService">Returns a validation message on failure or null on success.</param>
    public ServiceSelectionView(IReadOnlyList<ServiceDefinition> services,
        Func<ServiceDefinition, string, string?> addService, Func<Task> close)
    {
        var picker = new DropdownPicker
        {
            Title = LocalizationService.Get("SelectService"),
            ItemsSource = services.ToArray(),
            ItemDisplayBinding = new Binding(nameof(ServiceDefinition.Name)),
            AutomationId = "OfferServicePicker",
            HeightRequest = 48
        };
        SemanticProperties.SetDescription(picker, LocalizationService.Get("SelectService"));
        var unit = new Label { AutomationId = "OfferServiceUnit" };
        var price = new Label { AutomationId = "OfferServicePrice" };
        var quantity = new QuantityInput
        {
            Text = "1", HeightRequest = 48, WidthRequest = 180,
            HorizontalOptions = LayoutOptions.Start, AutomationId = "OfferServiceQuantity"
        };
        var error = new Label
        {
            TextColor = Color.FromArgb("B42318"), IsVisible = false,
            AutomationId = "OfferServiceError"
        };
        var add = new Button
        {
            Text = LocalizationService.Get("AddServiceToOffer"), ImageSource = "plus.png",
            BackgroundColor = Color.FromArgb("147EF0"), TextColor = Colors.White,
            AutomationId = "ConfirmAddService"
        };
        var cancel = new Button { Text = LocalizationService.Get("Cancel"), AutomationId = "CancelAddService" };

        void UpdateSelection()
        {
            var service = picker.SelectedItem as ServiceDefinition;
            unit.Text = service?.UnitOfMeasurement ?? "—";
            price.Text = service is null ? "—" : $"{service.PriceExcludingVat.ToString("N2", LocalizationService.Culture)} RON";
            var valid = service is not null && new ServiceDraft(service).TryBuild(out _);
            add.IsEnabled = valid;
            error.Text = LocalizationService.Get("InvalidServiceValidation");
            error.IsVisible = service is not null && !valid;
        }
        picker.SelectedIndexChanged += (_, _) => UpdateSelection();
        quantity.PropertyChanged += (sender, args) =>
        {
            if (args.PropertyName != nameof(QuantityInput.Text))
                return;
            quantity.HasError = !QuantityValue.TryParse(quantity.Text, out _);
            UpdateSelection();
            if (quantity.HasError)
            {
                error.Text = QuantityValue.ValidationMessage;
                error.IsVisible = true;
            }
        };

        var closing = false;
        async Task CloseAsync()
        {
            closing = true;
            add.IsEnabled = cancel.IsEnabled = false;
            try
            {
                await close();
            }
            finally
            {
                closing = false;
                cancel.IsEnabled = true;
                UpdateSelection();
            }
        }
        add.Clicked += async (_, _) =>
        {
            if (closing || picker.SelectedItem is not ServiceDefinition selected)
                return;
            quantity.HasError = !QuantityValue.TryParse(quantity.Text, out _);
            var message = addService(selected, quantity.Text);
            if (message is not null)
            {
                error.Text = message;
                error.IsVisible = true;
                return;
            }
            await CloseAsync();
        };
        cancel.Clicked += async (_, _) =>
        {
            if (!closing)
                await CloseAsync();
        };

        var buttons = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Auto }],
            ColumnSpacing = 12
        };
        buttons.Add(add);
        buttons.Add(cancel, 1);
        Content = new ModalFormLayout(Heading)
        {
            Children =
            {
                new Label { Text = LocalizationService.Get("SelectServiceHelp"), TextColor = Color.FromArgb("50627C") },
                FieldLabel("SelectService"),
                new Border
                {
                    Style = (Style)Application.Current!.Resources["InputBorderStyle"],
                    Content = picker
                },
                FieldLabel("ServiceUnit"), unit,
                FieldLabel("ServicePrice"), price,
                FieldLabel("Quantity"), quantity, error, buttons
            }
        };
        picker.SelectedIndex = services.Count > 0 ? 0 : -1;
        UpdateSelection();
    }

    private static Label FieldLabel(string key) => new()
    {
        Text = LocalizationService.Get(key), FontAttributes = FontAttributes.Bold
    };
}
