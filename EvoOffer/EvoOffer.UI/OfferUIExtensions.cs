using EvoOffer.Controls;
using Microsoft.Maui.Handlers;

namespace EvoOffer.UI;

public static class OfferUIExtensions
{
    public static MauiAppBuilder UseOfferUI(this MauiAppBuilder builder)
    {
#if IOS || MACCATALYST || WINDOWS
        builder.ConfigureMauiHandlers(handlers =>
            handlers.AddHandler<DropdownPicker, DropdownPickerHandler>());
#endif

        // The shared XAML borders own the input outline on every desktop platform.
        EntryHandler.Mapper.AppendToMapping("OfferInput", (handler, _) =>
        {
#if IOS || MACCATALYST
            handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
            handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
#endif
        });
        PickerHandler.Mapper.AppendToMapping("OfferInput", (handler, _) =>
        {
#if IOS || MACCATALYST
            handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
            handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
#endif
        });
        EditorHandler.Mapper.AppendToMapping("OfferInput", (handler, _) =>
        {
#if IOS || MACCATALYST
            handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
#endif
        });

        return builder;
    }
}
