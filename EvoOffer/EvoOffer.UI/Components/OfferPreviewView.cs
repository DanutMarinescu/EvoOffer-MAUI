using EvoOffer.Services;

namespace EvoOffer.UI.Components;

/// <summary>Displays a document with loading status, retry and close controls.</summary>
public sealed class OfferPreviewView : Grid
{
    private readonly WebView _pdfView;
    private readonly ActivityIndicator _loading;
    private readonly Label _status;
    private readonly Button _retry;
    private readonly string? _pdfUrl;
    private readonly bool _isTemplatePreview;
    private bool _closed;

    public string Heading { get; }

    public OfferPreviewView(WebViewSource source, Func<Task> close, bool isTemplatePreview = false)
    {
        ArgumentNullException.ThrowIfNull(source);
        _isTemplatePreview = isTemplatePreview;
        _pdfUrl = (source as UrlWebViewSource)?.Url;
        Heading = LocalizationService.Get(isTemplatePreview ? "Preview_TemplateTitle" : "Preview_OfferTitle");
        BackgroundColor = ResourceColor("PageBackground", "#F7F9FC");

        var title = new Label
        {
            Text = Heading, FontSize = 28, FontAttributes = FontAttributes.Bold,
            TextColor = ResourceColor("Ink", "#101D31")
        };
        SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level1);
        var closeButton = new Button { Text = LocalizationService.Get("Preview_Close"), AutomationId = "CloseOfferPreview" };
        SemanticProperties.SetHint(closeButton, isTemplatePreview ? LocalizationService.Get("Preview_ReturnSettings") : LocalizationService.Get("Preview_ReturnEditor"));
        closeButton.Clicked += async (_, _) =>
        {
            closeButton.IsEnabled = false;
            try
            {
                await close();
            }
            finally
            {
                closeButton.IsEnabled = true;
            }
        };

        var header = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Auto }],
            ColumnSpacing = 24,
            Padding = new Thickness(24, 20),
            BackgroundColor = Colors.White
        };
        header.Add(title);
        header.Add(closeButton, 1);

        _loading = new ActivityIndicator { IsRunning = true, WidthRequest = 24, HeightRequest = 24 };
        _status = new Label
        {
            Text = LocalizationService.Get("Preview_Loading"), VerticalOptions = LayoutOptions.Center,
            TextColor = ResourceColor("MutedInk", "#50627C"), AutomationId = "OfferPreviewStatus"
        };
        _retry = new Button { Text = LocalizationService.Get("Preview_Retry"), IsVisible = false, AutomationId = "RetryOfferPreview" };
        var statusBar = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            ],
            ColumnSpacing = 12, Padding = new Thickness(24, 8)
        };
        statusBar.Add(_loading);
        statusBar.Add(_status, 1);
        statusBar.Add(_retry, 2);

        // Windows' MAUI WebView uses WebView2, which renders local PDFs directly.
        _pdfView = new WebView { AutomationId = "OfferPdfPreview" };
        SemanticProperties.SetDescription(_pdfView, isTemplatePreview ? LocalizationService.Get("Preview_TemplateDescription") : LocalizationService.Get("Preview_OfferDescription"));
        _pdfView.Navigated += OnPdfNavigated;
        _pdfView.ProcessTerminated += (_, _) => ShowLoadError(canRetry: false);
        _pdfView.Source = source;
        _retry.Clicked += (_, _) =>
        {
            _retry.IsVisible = false;
            _loading.IsRunning = true;
            _loading.IsVisible = true;
            _status.Text = LocalizationService.Get("Preview_Loading");
            try
            {
                _pdfView.Reload();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"PDF viewer reload failed: {ex}");
                ShowLoadError(canRetry: false);
            }
        };

        RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)];
        this.Add(header);
        this.Add(statusBar, 0, 1);
        this.Add(_pdfView, 0, 2);
    }

    private void OnPdfNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (_closed || (_pdfUrl is not null && !string.Equals(e.Url, _pdfUrl, StringComparison.Ordinal)))
            return;

        if (e.Result != WebNavigationResult.Success)
        {
            ShowLoadError();
            return;
        }

        _loading.IsRunning = false;
        _loading.IsVisible = false;
        _retry.IsVisible = false;
        _status.Text = _isTemplatePreview
            ? LocalizationService.Get("Preview_TemplateInstructions")
            : LocalizationService.Get("Preview_OfferInstructions");
    }

    private void ShowLoadError(bool canRetry = true)
    {
        if (_closed)
            return;

        _loading.IsRunning = false;
        _loading.IsVisible = false;
        _retry.IsVisible = canRetry;
        _status.Text = canRetry
            ? LocalizationService.Get("Preview_LoadError")
            : LocalizationService.Get("Preview_ViewerStopped");
    }

    /// <summary>Disconnects the native viewer so the host can release the document.</summary>
    public void ReleaseViewer()
    {
        if (_closed)
            return;
        _closed = true;
        // Release the viewer before deleting the document so it no longer holds the PDF open.
        try
        {
            _pdfView.Handler?.DisconnectHandler();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"PDF viewer cleanup failed: {ex}");
        }
    }

    private static Color ResourceColor(string key, string fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : Color.FromArgb(fallback);
}
