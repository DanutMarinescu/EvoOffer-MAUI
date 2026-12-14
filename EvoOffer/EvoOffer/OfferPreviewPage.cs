using EvoOffer.Services;
using EvoOffer.UI.Components;

namespace EvoOffer;

/// <summary>Owns the temporary PDF while its viewer is open.</summary>
public sealed class OfferPreviewPage : ContentPage
{
    private readonly OfferPdfPreviewFile _previewFile;
    private readonly OfferPreviewView _preview;

    public OfferPreviewPage(OfferPdfPreviewFile previewFile, bool isTemplatePreview = false)
    {
        ArgumentNullException.ThrowIfNull(previewFile);
        _previewFile = previewFile;
        var source = new UrlWebViewSource { Url = new Uri(previewFile.FilePath).AbsoluteUri };
        _preview = new OfferPreviewView(source, () => Navigation.PopModalAsync(), isTemplatePreview);
        Title = _preview.Heading;
        Content = _preview;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        try
        {
            _preview.ReleaseViewer();
        }
        finally
        {
            _previewFile.Dispose();
        }
    }
}
