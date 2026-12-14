using EvoOffer.Models;
using EvoOffer.UI.Components;
using EvoOffer.ViewModels;

namespace EvoOffer;

/// <summary>Adds the service selected in the form to the current offer.</summary>
public sealed class ServiceSelectionPage : ContentPage
{
    public ServiceSelectionPage(IReadOnlyList<ServiceDefinition> services, MainViewModel offer)
    {
        var selector = new ServiceSelectionView(services,
            (service, quantity) => offer.TryAddService(service, quantity) ? null : offer.Status,
            () => Navigation.PopModalAsync());
        Title = selector.Heading;
        Content = selector;
    }
}
