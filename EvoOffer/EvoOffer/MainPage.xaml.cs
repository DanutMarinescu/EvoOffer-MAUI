using System.Text.Json;
using EvoOffer.Controls;
using EvoOffer.UI.Components;
using EvoOffer.Models;
using EvoOffer.Services;
using EvoOffer.ViewModels;

namespace EvoOffer;

public partial class MainPage : ContentPage
{
    private const string DefaultMessagePreference = "offer_default_message";
    private const string VatRatePreference = "offer_vat_percentage";
    private readonly MainViewModel _viewModel;
    private readonly IOfferPdfService _pdfService;
    private readonly SettingsStore _settingsStore = new(FileSystem.Current.AppDataDirectory);
    private AppSettings _settings;
    private bool? _usingSidebar;
    private bool? _usingCompactActions;
    private bool _openingDialog;

    partial void AddLibraryButton();

    public MainPage(IOfferPdfService pdfService)
    {
        ArgumentNullException.ThrowIfNull(pdfService);
        _pdfService = pdfService;
        var savedVatRate = Preferences.Default.Get(VatRatePreference, VatRateValue.Format(VatRateValue.Default));
        var initialSettings = new AppSettings
        {
            VatRate = VatRateValue.TryParse(savedVatRate, out var vatRate) ? vatRate : VatRateValue.Default,
            DefaultMessage = Preferences.Default.Get(DefaultMessagePreference, MainViewModel.DefaultCustomText)
        };
        var settingsLoadFailed = false;
        try
        {
            _settings = _settingsStore.Load(initialSettings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _settings = initialSettings;
            _settings.Normalize();
            settingsLoadFailed = true;
        }
        LocalizationService.SetLanguage(_settings.Language);
        InitializeComponent();
        AddLibraryButton();
        SettingsPathPicker.RestoreSavedAccess();
        _viewModel = new MainViewModel(_settings.VatRate, ProductCatalog.Empty);
        _viewModel.DefaultMessage = _settings.DefaultMessage;
        _viewModel.CustomText = _viewModel.DefaultMessage;
        if (settingsLoadFailed)
            _viewModel.SetStatus("SettingsLoadFailed");
        BindingContext = _viewModel;
        SizeChanged += OnPageSizeChanged;
        FormArea.SizeChanged += (_, _) =>
        {
            if (FormArea.Width > 0)
                Composer.SetCompact(FormArea.Width < 950);
        };
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        // Each new main page reloads the saved file once, after its controls are ready.
        // Returning from Settings must not reload the catalog or reset selections.
        Loaded -= OnLoaded;
        if (string.IsNullOrWhiteSpace(_settings.DataFilePath))
        {
            await _viewModel.ReloadCatalogAsync(_settings.DataFilePath);
            return;
        }

        WorkspaceHeaderView.SettingsEnabled = false;
        var previousStatus = _viewModel.Status;
        _viewModel.SetStatus("StatusLoadingCatalog");
        try
        {
            await _viewModel.ReloadCatalogAsync(_settings.DataFilePath);
            if (previousStatus == LocalizationService.Get("StatusReady"))
                _viewModel.SetStatus("StatusCatalogLoaded", _viewModel.Catalog.Items.Count);
            else
                _viewModel.Status = previousStatus;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Saved catalog could not be loaded: {ex}");
            _viewModel.SetStatus("StatusSavedCatalogUnavailable");
            await DisplayAlertAsync(LocalizationService.Get("CatalogUnavailable"), ex is CatalogImportException
                ? ex.Message
                : LocalizationService.Get("SavedCatalogReadFailed"), LocalizationService.Get("Ok"));
        }
        finally
        {
            WorkspaceHeaderView.SettingsEnabled = true;
        }
    }

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        if (Width <= 0 || Height <= 0)
            return;

        var sidebar = Width >= 1180;
        var shortWindow = Height < 820;
        var compact = shortWindow || !sidebar;
        PageLayout.Padding = shortWindow ? new Thickness(12) : compact ? new Thickness(16, 12, 16, 12) : new Thickness(24, 20, 24, 16);
        PageLayout.RowSpacing = shortWindow ? 8 : compact ? 12 : 18;
        WorkspaceHeaderView.UpdateLayout(Width, shortWindow, compact);
        ClientCard.UpdateLayout(shortWindow, compact);
        ItemsCard.Padding = shortWindow ? 12 : compact ? 16 : 20;
        ItemSection.RowSpacing = shortWindow ? 12 : 20;
        Composer.RowSpacing = shortWindow ? 8 : 12;

        var compactActions = !sidebar && Width < 1020;
        if (_usingSidebar == sidebar && _usingCompactActions == compactActions)
            return;
        _usingSidebar = sidebar;
        _usingCompactActions = compactActions;
        Workspace.ColumnDefinitions = sidebar
            ? [new() { Width = GridLength.Star }, new() { Width = 266 }]
            : [new() { Width = GridLength.Star }];
        Workspace.RowDefinitions = sidebar
            ? [new() { Height = GridLength.Star }]
            : [new() { Height = GridLength.Auto }, new() { Height = GridLength.Star }];
        Grid.SetRow(FormArea, sidebar ? 0 : 1);
        Grid.SetColumn(ActionsCard, sidebar ? 1 : 0);
        ActionsCard.UpdateLayout(sidebar, compactActions);
    }

    private void OnTableOverflowChanged(object? sender, bool hasOverflow) =>
        Footer.ShowColumnNavigation = hasOverflow;

    private async void OnFirstColumnsClicked(object? sender, EventArgs e) =>
        await ItemsTable.ScrollToFirstColumnAsync();

    private async void OnLastColumnsClicked(object? sender, EventArgs e) =>
        await ItemsTable.ScrollToLastColumnAsync();

    private async void OnGenerateClicked(object? sender, EventArgs e)
    {
        if (_openingDialog)
            return;
        _openingDialog = true;
        OfferPdfPreviewFile? previewFile = null;
        string? savedPdfPath = null;
        try
        {
            if (!_viewModel.TryValidateOffer(out var message))
            {
                await DisplayAlertAsync(LocalizationService.Get("CheckOffer"), message, LocalizationService.Get("Ok"));
                return;
            }

            if (!_pdfService.IsSupported)
            {
                await DisplayAlertAsync(LocalizationService.Get("PdfPreviewUnavailable"),
                    LocalizationService.Get("PdfPreviewPlatformUnavailable"), LocalizationService.Get("Ok"));
                return;
            }

#if WINDOWS
            try
            {
                _ = Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString();
            }
            // WinUI reports a missing runtime as HRESULT_FROM_WIN32(ERROR_FILE_NOT_FOUND).
            catch (Exception ex) when (ex.HResult == unchecked((int)0x80070002))
            {
                await DisplayAlertAsync(LocalizationService.Get("PdfViewerRequired"),
                    LocalizationService.Get("PdfViewerInstallHelp"), LocalizationService.Get("Ok"));
                return;
            }
#endif

            // Snapshot on the UI thread so later edits cannot change the PDF being generated.
            var offer = new OfferPdfData(_viewModel.ClientName, _viewModel.CustomText, _viewModel.Items, _settings,
                _viewModel.GeneralDiscount);
            ActionsCard.SetGenerating(true);
            _viewModel.SetStatus("StatusGeneratingPdf");
            previewFile = await OfferPdfPreviewFile.CreateAsync(_pdfService, offer, FileSystem.Current.CacheDirectory);
            savedPdfPath = await previewFile.SaveCopyAsync(_settings.SaveDirectory);
            await Navigation.PushModalAsync(new OfferPreviewPage(previewFile));
            previewFile = null; // The preview page now owns the temporary PDF.
            _viewModel.SetStatus("StatusPdfSaved", savedPdfPath);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Offer PDF preview failed: {ex}");
            if (savedPdfPath is null)
                _viewModel.SetStatus("StatusPdfSaveFailed");
            else
                _viewModel.SetStatus("StatusPdfSaved", savedPdfPath);
            await DisplayAlertAsync(savedPdfPath is null ? LocalizationService.Get("PdfSaveFailed") : LocalizationService.Get("PdfPreviewOpenFailed"),
                savedPdfPath is null
                    ? LocalizationService.Get("PdfSaveFailedHelp")
                    : LocalizationService.Format("PdfSavedPreviewFailedHelp", savedPdfPath), LocalizationService.Get("Ok"));
        }
        finally
        {
            previewFile?.Dispose();
            ActionsCard.SetGenerating(false);
            _openingDialog = false;
        }
    }

    private async void OnOfferDiscountClicked(object? sender, EventArgs e) => await OpenDiscountAsync();

    private async void OnItemDiscountRequested(object? sender, OfferLineItem item) =>
        await OpenDiscountAsync(item);

    private async Task OpenDiscountAsync(OfferLineItem? item = null)
    {
        if (_openingDialog)
            return;
        _openingDialog = true;
        try
        {
            await Navigation.PushModalAsync(new DiscountPage(_viewModel, item));
        }
        finally
        {
            _openingDialog = false;
        }
    }

    private async void OnAddServiceClicked(object? sender, EventArgs e)
    {
        if (_openingDialog)
            return;
        _openingDialog = true;
        try
        {
            if (_settings.Services.Count == 0)
            {
                await DisplayAlertAsync(LocalizationService.Get("Services"),
                    LocalizationService.Get("NoServicesAvailable"), LocalizationService.Get("Ok"));
                return;
            }
            await Navigation.PushModalAsync(new ServiceSelectionPage(_settings.Services, _viewModel));
        }
        finally
        {
            _openingDialog = false;
        }
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        if (_openingDialog)
            return;
        _openingDialog = true;
        try
        {
            var page = new ContentPage { Title = LocalizationService.Get("Settings") };
            var form = new SettingsForm(_settings, _viewModel.DefaultMessage, _viewModel.VatRate, _pdfService.IsSupported,
                new SettingsFormActions
                {
                    PickLogoAsync = SettingsPathPicker.PickLogoAsync,
                    PickDataFileAsync = SettingsPathPicker.PickDataFileAsync,
                    PickSaveDirectoryAsync = SettingsPathPicker.PickSaveDirectoryAsync,
                    SaveAsync = (draft, fileSelected) => SaveSettingsAsync(page, draft, fileSelected),
                    PreviewAsync = draft => PreviewSettingsAsync(page, draft),
                    CancelAsync = async () => await page.Navigation.PopModalAsync(),
                    AlertAsync = (title, message) => page.DisplayAlertAsync(title, message, LocalizationService.Get("Ok"))
                });
            page.Content = form;
            page.Disappearing += (_, _) =>
            {
                if (!form.IsBusy)
                    SettingsPathPicker.DiscardUnsavedAccess();
            };
            await Navigation.PushModalAsync(page);
        }
        finally
        {
            _openingDialog = false;
        }
    }

    private async Task PreviewSettingsAsync(ContentPage page, AppSettings previewSettings)
    {
        OfferPdfPreviewFile? previewFile = null;
        try
        {
            var sample = OfferPdfTemplatePreview.Create(previewSettings);
            previewFile = await OfferPdfPreviewFile.CreateAsync(_pdfService, sample, FileSystem.Current.CacheDirectory);
            var previewPage = new OfferPreviewPage(previewFile, isTemplatePreview: true);
            await page.Navigation.PushModalAsync(previewPage);
            previewFile = null; // The preview page takes ownership.
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Template preview failed: {ex}");
            await page.DisplayAlertAsync(LocalizationService.Get("TemplatePreviewFailed"),
                LocalizationService.Get("TemplatePreviewFailedHelp"), LocalizationService.Get("Ok"));
        }
        finally
        {
            previewFile?.Dispose();
        }
    }

    private async Task SaveSettingsAsync(ContentPage page, AppSettings settings, bool dataFileSelected)
    {
        var form = (SettingsForm)page.Content;
        var defaultMessageEdited = settings.DefaultMessage != _viewModel.DefaultMessage;
        settings.Normalize();
        ProductCatalog? importedCatalog = null;
        var importRequested = settings.DataFilePath is not null && (dataFileSelected
            || settings.DataFilePath != _settings.DataFilePath || _viewModel.Catalog.Items.Count == 0);
        if (importRequested)
        {
            form.ShowImportProgress();
            try
            {
                importedCatalog = await Task.Run(() => CatalogCsvImporter.ImportFile(settings.DataFilePath!, settings.VatRate));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CSV import failed: {ex}");
                await page.DisplayAlertAsync(LocalizationService.Get("CsvImportFailed"), (ex is CatalogImportException
                    ? ex.Message
                    : LocalizationService.Get("CsvReadFailedHelp"))
                    + LocalizationService.Get("PreviousSettingsUnchanged"), LocalizationService.Get("Ok"));
                return;
            }
        }

        try
        {
            _settingsStore.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await page.DisplayAlertAsync(LocalizationService.Get("SettingsNotSaved"), LocalizationService.Get("SettingsSaveFailedHelp"), LocalizationService.Get("Ok"));
            return;
        }

        _settings = settings;
        LocalizationService.SetLanguage(settings.Language);
        _viewModel.RefreshLocalization();
        _viewModel.VatRate = settings.VatRate;
        if (settings.DataFilePath is null)
            _viewModel.ApplyCatalog(ProductCatalog.Empty);
        else if (importedCatalog is not null)
            _viewModel.ApplyCatalog(importedCatalog);
        _viewModel.DefaultMessage = settings.DefaultMessage;
        if (defaultMessageEdited || MainViewModel.IsDefaultMessage(_viewModel.CustomText))
            _viewModel.CustomText = _viewModel.DefaultMessage;
        try
        {
            SettingsPathPicker.CommitSavedAccess(settings.LogoPath, settings.SaveDirectory, settings.DataFilePath);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Could not persist selected file access: {ex}");
            _viewModel.SetStatus("StatusFileAccessNotSaved");
            await page.DisplayAlertAsync(LocalizationService.Get("FileAccessNotSaved"),
                LocalizationService.Get("FileAccessNotSavedHelp"), LocalizationService.Get("Ok"));
            await Navigation.PopModalAsync();
            return;
        }
        if (importedCatalog is null)
            _viewModel.SetStatus("StatusSettingsSaved");
        else
            _viewModel.SetStatus("StatusCatalogImported", importedCatalog.Items.Count);
        if (importedCatalog is not null)
            await page.DisplayAlertAsync(LocalizationService.Get("ImportComplete"),
                LocalizationService.Format("CatalogImportedHelp", importedCatalog.Items.Count), LocalizationService.Get("Ok"));
        await Navigation.PopModalAsync();
    }

    private void OnExitClicked(object? sender, EventArgs e)
    {
        if (Window is { } window)
            Application.Current?.CloseWindow(window);
    }
}
