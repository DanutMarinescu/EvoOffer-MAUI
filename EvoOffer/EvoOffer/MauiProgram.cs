using EvoOffer.Services;
using Microsoft.Extensions.Logging;
using EvoOffer.UI;

namespace EvoOffer;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseOfferUI();

#if WINDOWS
        // WebView2 needs a writable cache even when the app is installed in Program Files.
        Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER",
            Path.Combine(FileSystem.Current.AppDataDirectory, "WebView2"));
        // Settings initializes native dependencies; only access it on supported MAUI targets.
        // Choose the appropriate QuestPDF license before production use:
        // https://www.questpdf.com/license/configuration.html
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Evaluation;
#endif
        // Configure PDF layout defaults here; callers can also override them per document.
        builder.Services.AddSingleton(new OfferPdfOptions());
        builder.Services.AddSingleton<IOfferPdfService, OfferPdfService>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
