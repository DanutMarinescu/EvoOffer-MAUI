using EvoOffer.Controls;
using EvoOffer.Models;
using EvoOffer.Services;

namespace EvoOffer.UI.Components;

public sealed class SettingsFormActions
{
    public required Func<Task<string?>> PickLogoAsync { get; init; }
    public required Func<Task<string?>> PickSaveDirectoryAsync { get; init; }
    public required Func<Task<string?>> PickDataFileAsync { get; init; }
    public required Func<AppSettings, bool, Task> SaveAsync { get; init; }
    public required Func<AppSettings, Task> PreviewAsync { get; init; }
    public required Func<Task> CancelAsync { get; init; }
    public required Func<string, string, Task> AlertAsync { get; init; }
}

public sealed class SettingsForm : ScrollView
{
    private readonly Button _saveButton;
    public bool IsBusy { get; private set; }

    public SettingsForm(AppSettings initial, string defaultMessage, decimal initialVatRate, bool canPreview, SettingsFormActions actions)
    {
        var dataFileSelected = false;
        var issuerEntry = CreateSettingsEntry(initial.IssuerName, LocalizationService.Get("IssuerName"), "IssuerName");
        var emailEntry = CreateSettingsEntry(initial.Email, LocalizationService.Get("EmailPlaceholder"), "Email");
        emailEntry.Keyboard = Keyboard.Email;
        SemanticProperties.SetDescription(emailEntry, LocalizationService.Get("Email"));
        var emailBorder = CreateSettingsInputBorder(emailEntry);
        var emailError = new Label
        {
            Text = ContactDataValue.EmailValidationMessage,
            TextColor = Color.FromArgb("B42318"),
            IsVisible = false,
            AutomationId = "EmailError"
        };
        bool ValidateEmail()
        {
            var isValid = ContactDataValue.IsValidEmail(emailEntry.Text);
            emailError.IsVisible = !isValid;
            emailBorder.Stroke = Color.FromArgb(isValid ? "B8C8DC" : "B42318");
            SemanticProperties.SetHint(emailEntry, isValid ? LocalizationService.Get("EmailAddress") : ContactDataValue.EmailValidationMessage);
            return isValid;
        }
        emailEntry.Unfocused += (_, _) => ValidateEmail();
        emailEntry.TextChanged += (_, _) =>
        {
            if (emailError.IsVisible)
                ValidateEmail();
        };
        var phoneEntry = CreateSettingsEntry(initial.PhoneNumber, LocalizationService.Get("PhoneNumber"), "PhoneNumber");
        phoneEntry.Keyboard = Keyboard.Numeric;
        phoneEntry.TextChanged += OnDigitsOnlyTextChanged;
        var addressLine1Entry = CreateSettingsEntry(initial.AddressLine1, LocalizationService.Get("StreetAndNumber"), "AddressLine1");
        SemanticProperties.SetDescription(addressLine1Entry, LocalizationService.Get("AddressLine1"));
        var addressLine2Entry = CreateSettingsEntry(initial.AddressLine2, LocalizationService.Get("CityPostalCodeCountry"), "AddressLine2");
        SemanticProperties.SetDescription(addressLine2Entry, LocalizationService.Get("AddressLine2"));
        var vatNumberEntry = CreateSettingsEntry(initial.VatNumber, LocalizationService.Get("VatNumber"), "VatNumber");
        vatNumberEntry.Keyboard = Keyboard.Numeric;
        vatNumberEntry.TextChanged += OnDigitsOnlyTextChanged;
        var languagePicker = new DropdownPicker
        {
            Title = LocalizationService.Get("Language"),
            ItemsSource = new[] { AppSettings.Romanian, AppSettings.English },
            SelectedItem = initial.Language,
            BackgroundColor = Colors.White,
            HeightRequest = 44,
            AutomationId = "Language"
        };
        SemanticProperties.SetDescription(languagePicker, LocalizationService.Get("Language"));
        var editor = new Editor
        {
            Text = defaultMessage,
            HeightRequest = 180,
            BackgroundColor = Colors.Transparent
        };
        SemanticProperties.SetDescription(editor, LocalizationService.Get("DefaultOfferMessageLabel"));
        var vatEntry = new Entry
        {
            Text = VatRateValue.Format(initialVatRate),
            Keyboard = Keyboard.Numeric,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = 44,
            AutomationId = "VatPercentage"
        };
        SemanticProperties.SetDescription(vatEntry, LocalizationService.Get("VatPercentage"));
        var vatError = new Label
        {
            Text = VatRateValue.ValidationMessage,
            TextColor = Color.FromArgb("B42318"),
            IsVisible = false
        };
        vatEntry.TextChanged += (_, _) => vatError.IsVisible = false;
        _saveButton = new Button { Text = LocalizationService.Get("SaveSettings"), BackgroundColor = Color.FromArgb("147EF0"), TextColor = Colors.White };
        var cancel = new Button { Text = LocalizationService.Get("Cancel") };

        var logoPathEntry = CreateSettingsEntry(initial.LogoPath ?? string.Empty, LocalizationService.Get("NoLogoSelected"), "LogoPath");
        logoPathEntry.IsReadOnly = true;
        SemanticProperties.SetDescription(logoPathEntry, LocalizationService.Get("LogoImagePath"));
        var saveDirectoryEntry = CreateSettingsEntry(initial.SaveDirectory, LocalizationService.Get("SaveDirectory"), "SaveDirectory");
        saveDirectoryEntry.IsReadOnly = true;
        var dataFilePathEntry = CreateSettingsEntry(initial.DataFilePath ?? string.Empty, LocalizationService.Get("NoCsvSelected"), "DataFilePath");
        dataFilePathEntry.IsReadOnly = true;
        SemanticProperties.SetDescription(dataFilePathEntry, LocalizationService.Get("DataFilePath"));
        var browseLogo = new Button { Text = LocalizationService.Get("Browse"), ImageSource = "folder.png", AutomationId = "BrowseLogo", Padding = new Thickness(12, 8) };
        var browseDirectory = new Button { Text = LocalizationService.Get("Browse"), ImageSource = "folder.png", AutomationId = "BrowseSaveDirectory", Padding = new Thickness(12, 8) };
        var browseDataFile = new Button { Text = LocalizationService.Get("Browse"), ImageSource = "folder.png", AutomationId = "BrowseDataFile", Padding = new Thickness(12, 8) };
        SemanticProperties.SetDescription(browseLogo, LocalizationService.Get("BrowseLogo"));
        SemanticProperties.SetDescription(browseDirectory, LocalizationService.Get("BrowseSaveDirectory"));
        SemanticProperties.SetDescription(browseDataFile, LocalizationService.Get("BrowseDataFile"));
        var removeLogo = new Button
        {
            Text = LocalizationService.Get("RemoveLogo"), AutomationId = "RemoveLogo", HorizontalOptions = LayoutOptions.Start,
            IsEnabled = !string.IsNullOrWhiteSpace(logoPathEntry.Text)
        };
        removeLogo.Clicked += (_, _) =>
        {
            logoPathEntry.Text = string.Empty;
            removeLogo.IsEnabled = false;
        };
        var clearDataFile = new Button
        {
            Text = LocalizationService.Get("ClearSelection"), AutomationId = "ClearDataFile", HorizontalOptions = LayoutOptions.Start,
            IsEnabled = !string.IsNullOrWhiteSpace(dataFilePathEntry.Text)
        };
        clearDataFile.Clicked += (_, _) =>
        {
            dataFilePathEntry.Text = string.Empty;
            clearDataFile.IsEnabled = false;
            dataFileSelected = true;
        };
        async Task BrowsePathAsync(Func<Task<string?>> pick, Entry entry)
        {
            if (IsBusy)
                return;
            IsBusy = true;
            _saveButton.IsEnabled = cancel.IsEnabled = browseLogo.IsEnabled = browseDirectory.IsEnabled =
                browseDataFile.IsEnabled = removeLogo.IsEnabled = clearDataFile.IsEnabled = false;
            try
            {
                var path = await pick();
                if (path is not null)
                {
                    entry.Text = path;
                    if (entry == dataFilePathEntry)
                        dataFileSelected = true;
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException) when (entry == dataFilePathEntry)
            {
                await actions.AlertAsync(LocalizationService.Get("DataFileSelectionFailed"), LocalizationService.Get("ChooseCsvFile"));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Settings path picker failed: {ex}");
                await actions.AlertAsync(LocalizationService.Get("PathSelectionFailed"), LocalizationService.Get("PathSelectionFailedHelp"));
            }
            finally
            {
                IsBusy = false;
                _saveButton.IsEnabled = cancel.IsEnabled = browseLogo.IsEnabled = browseDirectory.IsEnabled = browseDataFile.IsEnabled = true;
                removeLogo.IsEnabled = !string.IsNullOrWhiteSpace(logoPathEntry.Text);
                clearDataFile.IsEnabled = !string.IsNullOrWhiteSpace(dataFilePathEntry.Text);
            }
        }
        browseLogo.Clicked += async (_, _) => await BrowsePathAsync(actions.PickLogoAsync, logoPathEntry);
        browseDirectory.Clicked += async (_, _) => await BrowsePathAsync(actions.PickSaveDirectoryAsync, saveDirectoryEntry);
        browseDataFile.Clicked += async (_, _) => await BrowsePathAsync(actions.PickDataFileAsync, dataFilePathEntry);
        var primaryColorPicker = new SettingsColorPicker(LocalizationService.Get("PrimaryColor"), initial.PdfPrimaryColor, "PdfPrimaryColor");
        var secondaryColorPicker = new SettingsColorPicker(LocalizationService.Get("SecondaryColor"), initial.PdfSecondaryColor, "PdfSecondaryColor");
        var textColorPicker = new SettingsColorPicker(LocalizationService.Get("TextColor"), initial.PdfTextColor, "PdfTextColor");
        var colorPickers = new[] { primaryColorPicker, secondaryColorPicker, textColorPicker };
        var templateColors = new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                new Label { Text = LocalizationService.Get("TemplateColors"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                new Label
                {
                    Text = LocalizationService.Get("TemplateColorsHelp"),
                    TextColor = Color.FromArgb("50627C")
                },
                primaryColorPicker, secondaryColorPicker, textColorPicker
            }
        };
        var templateSelector = new PdfTemplateSelector(initial.PdfTemplateId, canPreview, templateColors);
        var servicesEditor = new SettingsServicesEditor(initial.Services);
        async Task<bool> ValidateTemplateColorsAsync()
        {
            SettingsColorPicker? firstInvalid = null;
            foreach (var picker in colorPickers)
                if (!picker.Validate())
                    firstInvalid ??= picker;
            if (firstInvalid is null)
                return true;
            await ScrollToAsync(firstInvalid, ScrollToPosition.Center, true);
            firstInvalid.FocusHexEntry();
            return false;
        }
        AppSettings ReadDraftSettings(decimal vatRate, List<ServiceDefinition>? services = null) => new()
        {
            IssuerName = issuerEntry.Text ?? string.Empty,
            LogoPath = logoPathEntry.Text,
            SaveDirectory = saveDirectoryEntry.Text ?? AppSettings.DefaultSaveDirectory,
            DataFilePath = dataFilePathEntry.Text,
            Email = emailEntry.Text?.Trim() ?? string.Empty,
            PhoneNumber = ContactDataValue.DigitsOnly(phoneEntry.Text),
            AddressLine1 = addressLine1Entry.Text ?? string.Empty,
            AddressLine2 = addressLine2Entry.Text ?? string.Empty,
            VatNumber = ContactDataValue.DigitsOnly(vatNumberEntry.Text),
            Language = languagePicker.SelectedItem as string ?? AppSettings.Romanian,
            PdfTemplateId = templateSelector.SelectedTemplateId,
            PdfPrimaryColor = primaryColorPicker.SelectedColorHex,
            PdfSecondaryColor = secondaryColorPicker.SelectedColorHex,
            PdfTextColor = textColorPicker.SelectedColorHex,
            VatRate = vatRate,
            DefaultMessage = editor.Text ?? string.Empty,
            Services = services ?? []
        };

        var buttons = new HorizontalStackLayout { Spacing = 12, Children = { _saveButton, cancel } };
        Content = new VerticalStackLayout
        {
            Padding = 32, Spacing = 12, MaximumWidthRequest = 760, HorizontalOptions = LayoutOptions.Fill,
            Children =
            {
                new Label { Text = LocalizationService.Get("Settings"), FontSize = 28, FontAttributes = FontAttributes.Bold },
                templateSelector,
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("IssuerName"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                CreateSettingsInputBorder(issuerEntry),
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("Logo"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                new Label { Text = LocalizationService.Get("LogoHelp"), TextColor = Color.FromArgb("50627C") },
                CreateSettingsPathRow(logoPathEntry, browseLogo),
                removeLogo,
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("SaveDirectory"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                new Label { Text = LocalizationService.Get("SaveDirectoryHelp"), TextColor = Color.FromArgb("50627C") },
                CreateSettingsPathRow(saveDirectoryEntry, browseDirectory),
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("DataFile"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                new Label { Text = LocalizationService.Get("DataFileRequiredHeadersHelp"), TextColor = Color.FromArgb("50627C") },
                new Label { Text = LocalizationService.Get("DataFileVariantHeadersHelp"), TextColor = Color.FromArgb("50627C") },
                new Label { Text = LocalizationService.Get("DataFileDimensionsHelp"), TextColor = Color.FromArgb("50627C") },
                new Label { Text = LocalizationService.Get("DataFileCategoriesHelp"), TextColor = Color.FromArgb("50627C") },
                CreateSettingsPathRow(dataFilePathEntry, browseDataFile),
                clearDataFile,
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                servicesEditor,
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("ContactData"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                new Label { Text = LocalizationService.Get("Email"), FontAttributes = FontAttributes.Bold },
                emailBorder,
                emailError,
                new Label { Text = LocalizationService.Get("PhoneNumber"), FontAttributes = FontAttributes.Bold },
                CreateSettingsInputBorder(phoneEntry),
                new Label { Text = LocalizationService.Get("AddressLine1"), FontAttributes = FontAttributes.Bold },
                CreateSettingsInputBorder(addressLine1Entry),
                new Label { Text = LocalizationService.Get("AddressLine2"), FontAttributes = FontAttributes.Bold },
                CreateSettingsInputBorder(addressLine2Entry),
                new Label { Text = LocalizationService.Get("VatNumber"), FontAttributes = FontAttributes.Bold },
                CreateSettingsInputBorder(vatNumberEntry),
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("Language"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                CreateSettingsInputBorder(languagePicker),
                new Label { Text = LocalizationService.Get("LanguageHelp"), TextColor = Color.FromArgb("50627C") },
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("DefaultOfferMessageLabel"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                new Label { Text = LocalizationService.Get("DefaultOfferMessageHelp"), TextColor = Color.FromArgb("50627C") },
                CreateSettingsInputBorder(editor),
                new BoxView { HeightRequest = 1, Color = Color.FromArgb("D2DCE8"), HorizontalOptions = LayoutOptions.Fill },
                new Label { Text = LocalizationService.Get("VatPercentageLabel"), FontSize = 18, FontAttributes = FontAttributes.Bold },
                new Label { Text = LocalizationService.Get("VatPercentageHelp"), TextColor = Color.FromArgb("50627C") },
                CreateSettingsInputBorder(vatEntry),
                vatError, buttons
            }
        };

        templateSelector.PreviewRequested += async (_, _) =>
        {
            if (IsBusy)
                return;
            if (!await ValidateTemplateColorsAsync())
                return;
            if (!VatRateValue.TryParse(vatEntry.Text, out var previewVatRate))
            {
                vatError.IsVisible = true;
                await actions.AlertAsync(LocalizationService.Get("CheckVatPercentage"), VatRateValue.ValidationMessage);
                vatEntry.Focus();
                return;
            }

            IsBusy = true;
            IsEnabled = false;
            templateSelector.SetPreviewBusy(true);
            try
            {
                var draft = ReadDraftSettings(previewVatRate);
                draft.Normalize();
                await actions.PreviewAsync(draft);
            }
            finally
            {
                templateSelector.SetPreviewBusy(false);
                IsEnabled = true;
                IsBusy = false;
            }
        };

        _saveButton.Clicked += async (_, _) =>
        {
            if (IsBusy)
                return;
            if (!await ValidateTemplateColorsAsync())
                return;
            if (!servicesEditor.TryReadServices(out var services, out var invalidServiceEntry))
            {
                await ScrollToAsync(invalidServiceEntry!, ScrollToPosition.Center, true);
                invalidServiceEntry!.Focus();
                return;
            }
            if (!ValidateEmail())
            {
                await ScrollToAsync(0, 0, true);
                emailEntry.Focus();
                return;
            }

            if (!VatRateValue.TryParse(vatEntry.Text, out var vatRate))
            {
                vatError.IsVisible = true;
                vatEntry.Focus();
                return;
            }

            IsBusy = true;
            IsEnabled = false;
            try
            {
                await actions.SaveAsync(ReadDraftSettings(vatRate, services), dataFileSelected);
            }
            finally
            {
                IsBusy = false;
                IsEnabled = true;
                _saveButton.Text = LocalizationService.Get("SaveSettings");
            }
        };
        cancel.Clicked += async (_, _) => await actions.CancelAsync();
    }

    public void ShowImportProgress() => _saveButton.Text = LocalizationService.Get("Importing");

    private static Entry CreateSettingsEntry(string text, string placeholder, string automationId)
    {
        var entry = new Entry
        {
            Text = text,
            Placeholder = placeholder,
            AutomationId = automationId,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = 44,
            IsSpellCheckEnabled = false,
            IsTextPredictionEnabled = false
        };
        SemanticProperties.SetDescription(entry, placeholder);
        return entry;
    }

    private static Border CreateSettingsInputBorder(View input) => new()
    {
        Stroke = Color.FromArgb("B8C8DC"),
        StrokeThickness = 1,
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
        BackgroundColor = Color.FromArgb("EFF4FA"),
        Padding = new Thickness(12, 6),
        Content = input
    };

    private static Grid CreateSettingsPathRow(Entry path, Button browse)
    {
        var row = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            ],
            ColumnSpacing = 12
        };
        row.Add(CreateSettingsInputBorder(path));
        row.Add(browse, 1);
        return row;
    }

    private static void OnDigitsOnlyTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not Entry entry)
            return;
        var text = e.NewTextValue ?? string.Empty;
        var digits = ContactDataValue.DigitsOnly(text);
        if (text == digits)
            return;

        var cursor = Math.Clamp(entry.CursorPosition, 0, text.Length);
        var filteredCursor = ContactDataValue.DigitsOnly(text[..cursor]).Length;
        entry.Text = digits;
        entry.CursorPosition = filteredCursor;
    }
}
