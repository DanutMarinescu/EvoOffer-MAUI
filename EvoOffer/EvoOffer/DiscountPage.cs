using EvoOffer.Models;
using EvoOffer.UI.Components;
using EvoOffer.ViewModels;

namespace EvoOffer;

/// <summary>Applies the discount editor's result to the current offer or line item.</summary>
public sealed class DiscountPage : ContentPage
{
    public DiscountPage(MainViewModel offer, OfferLineItem? item = null)
    {
        var editor = new DiscountEditorView(
            () => item?.OriginalTotal ?? offer.TotalBeforeGeneralDiscount,
            item is null ? offer.GeneralDiscount : item.Discount,
            discount =>
            {
                if (item is null)
                    offer.GeneralDiscount = discount;
                else
                    item.Discount = discount;
            },
            () => Navigation.PopModalAsync(), item);
        Title = editor.Heading;
        Content = editor;
    }
}
