using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lamina.Contracts.Services;
using Lamina.Helpers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Storage;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Lamina.ViewModels;

public partial class SettingsViewModel : ObservableRecipient
{
    private readonly IThemeSelectorService _themeSelectorService;
    private readonly IMicaService _micaService;
    private readonly ILocalSettingsService _localSettingsService;
    private static readonly HttpClient _httpClient = new();
    private const string PendingInstallerFlagKey = "PendingUpdateReady";
    private const string PendingInstallerFileKey = "PendingUpdateFileName";
    private const string PendingInstallerVersionKey = "PendingUpdateVersion";
    private const string PendingInstallerHashKey = "PendingUpdateSha256";

    // Automatically gets App Version so I don't have to Increment EVERYTIME. Yaaaaaay! 🎉
    static PackageVersion pv = Package.Current.Id.Version;
    private readonly string CurrentAppVersion = $"{pv.Major}.{pv.Minor}.{pv.Build}.{pv.Revision}";

    private static bool _isCheckingUpdates; // No
    private int _tapCount = 0; // 3435 is My Favorite Number because, 3^3 + 4^4 + 3^3 + 5^5 = 3435! :)

    [ObservableProperty] private string _appVersionText;
    [ObservableProperty] private int _selectedThemeIndex;
    [ObservableProperty] private int _selectedBackdropIndex;
    [ObservableProperty] private int _defaultCalculatorIndex;
    [ObservableProperty] private bool _isBackdropCardDisabled;
    [ObservableProperty] private bool _isRememberLastOpened;

    public SettingsViewModel(IThemeSelectorService themeSelectorService, IMicaService micaService, ILocalSettingsService localSettingsService)
    {
        // All the Glassy UI Settings Stuff.
        _themeSelectorService = themeSelectorService;
        _micaService = micaService;
        _localSettingsService = localSettingsService;

        // Index for iLikeToFryMyEyes (Light) and Dark theme or whatever Binbows 11 says.
        _selectedThemeIndex = (int)_themeSelectorService.Theme;
        _defaultCalculatorIndex = DefaultCalculatorPreference.GetIndex();
        _isRememberLastOpened = DefaultCalculatorPreference.GetRememberLastOpened();

        // Check Windows version and handle Windows 10 restrictions
        bool isWindows10 = Services.WindowsVersionService.IsWindows10();
        IsBackdropCardDisabled = isWindows10;

        // The backdrop is initialized before any page is shown.
        _selectedBackdropIndex = _micaService.CurrentBackdropIndex;

        AppVersionText = $" v{CurrentAppVersion}";
    }

    partial void OnSelectedThemeIndexChanged(int value) => _themeSelectorService.SetThemeAsync((ElementTheme)value);

    partial void OnDefaultCalculatorIndexChanged(int value)
    {
        DefaultCalculatorPreference.SetIndex(value);
        if (App.MainWindow.Content is Lamina.Views.ShellPage shellPage)
            shellPage.SetDefaultCalculatorOrder(value);
    }

    partial void OnIsRememberLastOpenedChanged(bool value) =>
        DefaultCalculatorPreference.SetRememberLastOpened(value);

    partial void OnSelectedBackdropIndexChanged(int value)
    {
        // Prevent backdrop changes on Windows 10, but still apply Acrylic
        if (IsBackdropCardDisabled)
        {
            // Force back to Acrylic (index 2) and apply it
            SelectedBackdropIndex = 2;
            _micaService.SetBackdrop(2);
            _ = _micaService.SaveMicaSettingAsync(2);
            return;
        }

        _micaService.SetBackdrop(value);
        _ = _micaService.SaveMicaSettingAsync(value);
    }

    [RelayCommand]
    private async Task OpenRepo() => await Windows.System.Launcher.LaunchUriAsync(new Uri("https://github.com/Chill-Astro/Lamina-Calculator"));

    [RelayCommand]
    private async Task OpenProfile() => await Windows.System.Launcher.LaunchUriAsync(new Uri("https://github.com/Chill-Astro"));

    [RelayCommand]
    private Task ShowLicense()
    {
        var licenseContent = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                new RowDefinition { Height = GridLength.Auto }
            }
        };
        licenseContent.Children.Add(new TextBlock
        {
            Text = "License & Credits",
            FontSize = 18,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        });

        var paragraph = new Microsoft.UI.Xaml.Documents.Paragraph();

        // Chill-Astro MIT License
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "MIT License\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Copyright (c) 2027 Chill-Astro Software\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.\n\n" });

        // Microsoft MIT License
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Copyright (c) Microsoft Corporation. All rights reserved.\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "MIT License\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Permission is hereby granted, free of charge, to any person obtaining a copy\nof this software and associated documentation files (the \"Software\"), to deal\nin the Software without restriction, including without limitation the rights\nto use, copy, modify, merge, publish, distribute, sublicense, and/or sell\ncopies of the Software, and to permit persons to whom the Software is\nfurnished to do so, subject to the following conditions:\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "The above copyright notice and this permission notice shall be included in all\ncopies or substantial portions of the Software.\n\n" });
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR\nIMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,\nFITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE\nAUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER\nLIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,\nOUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE\nSOFTWARE.\n\n" });

        // Attribution with hyperlinks (bullet points)
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "• Icons from " });
        var svgRepoLink = new Microsoft.UI.Xaml.Documents.Hyperlink
        {
            NavigateUri = new Uri("https://www.svgrepo.com/")
        };
        svgRepoLink.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "SVG REPO" });
        svgRepoLink.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new Uri("https://www.svgrepo.com/"));
        paragraph.Inlines.Add(svgRepoLink);
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "\n" });

        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "• Font Produced using " });
        var icomoonLink = new Microsoft.UI.Xaml.Documents.Hyperlink
        {
            NavigateUri = new Uri("https://icomoon.io/")
        };
        icomoonLink.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Icomoon" });
        icomoonLink.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new Uri("https://icomoon.io/"));
        paragraph.Inlines.Add(icomoonLink);
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "\n" });

        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "• Installer using " });
        var innoLink = new Microsoft.UI.Xaml.Documents.Hyperlink
        {
            NavigateUri = new Uri("https://jrsoftware.org/isinfo.php")
        };
        innoLink.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Inno Setup by JRSoftware" });
        innoLink.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new Uri("https://jrsoftware.org/isinfo.php"));
        paragraph.Inlines.Add(innoLink);
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "\n" });

        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "• Some glyphs from " });
        var calcLink = new Microsoft.UI.Xaml.Documents.Hyperlink
        {
            NavigateUri = new Uri("https://github.com/microsoft/calculator")
        };
        calcLink.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "Microsoft Calculator" });
        calcLink.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new Uri("https://github.com/microsoft/calculator"));
        paragraph.Inlines.Add(calcLink);
        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "\n" });

        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "• Currency Rates by Free Plan of " });
        var apiLink = new Microsoft.UI.Xaml.Documents.Hyperlink
        {
            NavigateUri = new Uri("https://app.exchangerate-api.com")
        };
        apiLink.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "ExchangeRate API" });
        apiLink.Click += async (_, _) => await Windows.System.Launcher.LaunchUriAsync(new Uri("https://app.exchangerate-api.com"));
        paragraph.Inlines.Add(apiLink);

        var licenseRichTextBlock = new RichTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13
        };
        licenseRichTextBlock.Blocks.Add(paragraph);

        var licenseScrollViewer = new ScrollViewer
        {
            MaxHeight = 320,
            Content = licenseRichTextBlock,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollMode = ScrollMode.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetRow(licenseScrollViewer, 1);
        licenseContent.Children.Add(licenseScrollViewer);

        var closeButton = IconMessageDialog.CreateButton(
            "Close", "\uE711", "AccentButtonStyle");
        closeButton.HorizontalAlignment = HorizontalAlignment.Center;
        closeButton.Margin = new Thickness(0, 12, 0, 0);
        Grid.SetRow(closeButton, 2);

        licenseContent.Children.Add(closeButton);
        Action closePopup = null;
        closeButton.Click += (_, _) => closePopup?.Invoke();

        var shell = App.MainWindow.Content as Lamina.Views.ShellPage;
        shell?.ShowCenteredPopup(
            licenseContent,
            () => closePopup = null,
            close => closePopup = close);
        return Task.CompletedTask;
    }

    [RelayCommand]
    public async Task VersionTap()
    {
        _tapCount++;
        if (_tapCount == 5)
        {
            _tapCount = 0; // Reset
            await ShowEasterEgg();
        }
    }

    [RelayCommand]
    private Task ShowEasterEgg()
    {
        var eggContent = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
                new RowDefinition { Height = GridLength.Auto }
            }
        };
        eggContent.Children.Add(new TextBlock
        {
            Text = "Here's a Cute Art! (✿◡‿◡)",
            FontSize = 18,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 12)
        });
        var eggBody = new StackPanel
        {
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        eggBody.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(5),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = new Image
            {
                Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri("ms-appx:///Assets/EasterEgg.png")),
                MaxWidth = 300,
                Stretch = Stretch.Uniform
            }
        });

        var eggScrollViewer = new ScrollViewer
        {
            MaxHeight = 300,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollMode = ScrollMode.Auto,
            Content = eggBody
        };
        Grid.SetRow(eggScrollViewer, 1);
        eggContent.Children.Add(eggScrollViewer);

        var closeButton = IconMessageDialog.CreateButton(
            "Nice!", "\uE8E1", "AccentButtonStyle");
        closeButton.HorizontalAlignment = HorizontalAlignment.Center;
        closeButton.Margin = new Thickness(0, 12, 0, 0);
        Grid.SetRow(closeButton, 2);
        eggContent.Children.Add(closeButton);

        Action closePopup = null;
        closeButton.Click += (_, _) => closePopup?.Invoke();

        var shell = App.MainWindow.Content as Lamina.Views.ShellPage;
        shell?.ShowCenteredPopup(
            eggContent,
            () => closePopup = null,
            close => closePopup = close);
        return Task.CompletedTask;
    }


    [RelayCommand]
    private Task CheckForUpdates() => CheckForUpdatesAsync(false);

    public async Task CheckForUpdatesOnStartupAsync()
    {
        if (IsUpdateCheckEnabled)
            await CheckForUpdatesAsync(true);
        else
            await TryResumePendingUpdateAsync(onlineLatestVersion: null);
    }

    private async Task CheckForUpdatesAsync(bool isStartupCheck)
    {
        if (_isCheckingUpdates) return;
        _isCheckingUpdates = true;
        Version? onlineLatestVersion = null;

        try
        {
            // Our centralized update endpoint!
            string jsonUrl = "https://chill-astro.github.io/assets/data/repo-data.json";

            // Local Server
            //string jsonUrl = "http://localhost:8000/assets/data/repo-data.json";

            string response = await _httpClient.GetStringAsync(jsonUrl);

            using JsonDocument document = JsonDocument.Parse(response);

            JsonElement lamina = document.RootElement.GetProperty("lamina");

            string latestTag = lamina.GetProperty("tag").GetString()
                ?? throw new Exception("Missing Version Tag.");

            string setupUrl = lamina.GetProperty("downloads")
                .GetProperty("setup").GetString()
                ?? throw new Exception("Missing Setup URL.");

            // Only the universal Setup.exe needs a SHA-256 checksum.
            // Fail closed: never install when the hash is absent or malformed.
            string expectedSetupHash = lamina.GetProperty("sha256")
                .GetProperty("setup").GetString()
                ?? throw new InvalidDataException("Missing Setup.exe SHA-256 Checksum.");

            if (expectedSetupHash.Length != 64 ||
                !System.Text.RegularExpressions.Regex.IsMatch(
                    expectedSetupHash, @"\A[0-9a-fA-F]{64}\z"))
                throw new InvalidDataException("Invalid Setup.exe SHA-256 checksum.");

            string cleanVersion = latestTag.Trim().TrimStart('v', 'V');

            if (!Version.TryParse(cleanVersion, out Version? latestVersion))
            {
                if (isStartupCheck) return;
                await ShowUpdaterMessageDialogAsync("\uEA39", "Check Failed!");
                return;
            }
            onlineLatestVersion = latestVersion;

            Version currentVersion = Version.Parse(CurrentAppVersion);

            if (latestVersion > currentVersion &&
                (!Uri.TryCreate(setupUrl, UriKind.Absolute, out Uri? uri)
                 || uri.Scheme != Uri.UriSchemeHttps
                 || uri.Host != "github.com"
                 || !uri.AbsolutePath.StartsWith(
                     "/Chill-Astro/Lamina-Calculator/releases/download/",
                     StringComparison.OrdinalIgnoreCase)))
            {
                throw new Exception("Invalid installer URL.");
            }

            if (await TryResumePendingUpdateAsync(onlineLatestVersion))
                return;

            if (latestVersion > currentVersion)
            {
                string safeLatestVersion = latestTag.Trim().TrimStart('v', 'V');
                string existingInstallerPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads",
                    $"Lamina_{safeLatestVersion}_Update.exe");
                bool existingInstallerIsValid = false;
                if (File.Exists(existingInstallerPath))
                {
                    try
                    {
                        await VerifyInstallerAsync(
                            existingInstallerPath,
                            expectedSetupHash,
                            CancellationToken.None);
                        existingInstallerIsValid = true;
                    }
                    catch (Exception ex) when (ex is IOException or InvalidDataException
                        or FormatException or UnauthorizedAccessException)
                    {
                        // The download flow will remove and replace an invalid installer.
                    }
                }

                if (existingInstallerIsValid)
                {
                    SavePendingInstaller(
                        existingInstallerPath, safeLatestVersion, expectedSetupHash);
                    if (await ShowReadyToInstallDialogAsync())
                    {
                        try
                        {
                            LaunchInstaller(existingInstallerPath);
                            Application.Current.Exit();
                        }
                        catch (Exception ex)
                        {
                            await DisplayDialog("Update Failed", ex.Message);
                        }
                    }
                    return;
                }

                if (await ShowUpdateAvailableDialogAsync(latestVersion.ToString()))
                {
                    await DownloadAndInstallUpdate(setupUrl, latestTag, expectedSetupHash);
                }
            }
            else if (!isStartupCheck && latestVersion < currentVersion)
            {
                await ShowUpdaterMessageDialogAsync("\uE7BA", "THIS IS A DEV BUILD!");
            }
            else if (!isStartupCheck)
            {
                await ShowUpdaterMessageDialogAsync("\uE930", "Lamina ✦ is UP TO DATE!");
            }
        }
        catch (Exception ex)
        {
            try
            {
                if (await TryResumePendingUpdateAsync(onlineLatestVersion))
                    return;
            }
            catch (Exception resumeException)
            {
                Debug.WriteLine($"Pending update resume failed: {resumeException.Message}");
            }

            if (isStartupCheck)
            {
                Debug.WriteLine($"Startup update check failed: {ex.Message}");
                return;
            }
            await ShowUpdaterMessageDialogAsync("\uEA39", "Update Check Failed!");
        }
        finally
        {
            _isCheckingUpdates = false;
        }
    }

    private async Task DownloadAndInstallUpdate(string setupUrl, string version, string expectedSetupHash)
    {
        string downloadsFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        string safeVersion = version.Trim().TrimStart('v', 'V');
        if (!Version.TryParse(safeVersion, out _))
        {
            await DisplayDialog("Update Failed", "Invalid Installer Version.");
            return;
        }

        string downloadPath = Path.Combine(downloadsFolder,
            $"Lamina_{safeVersion}_Update.exe");
        Directory.CreateDirectory(downloadsFolder);

        // Skip the download only when the existing installer passes the same checks.
        if (File.Exists(downloadPath))
        {
            bool existingInstallerIsValid = false;
            try
            {
                await VerifyInstallerAsync(downloadPath, expectedSetupHash, CancellationToken.None);
                SavePendingInstaller(downloadPath, safeVersion, expectedSetupHash);
                existingInstallerIsValid = true;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException
                or FormatException or UnauthorizedAccessException)
            {
                try { File.Delete(downloadPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }

            if (existingInstallerIsValid)
            {
                if (await ShowReadyToInstallDialogAsync())
                {
                    try
                    {
                        LaunchInstaller(downloadPath);
                        Application.Current.Exit();
                    }
                    catch (Exception ex)
                    {
                        await DisplayDialog("Update Failed", ex.Message);
                    }
                }
                return;
            }
        }

        bool completed = false;
        bool launched = false;

        using var cancellation = new CancellationTokenSource();

        var progressBar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            IsIndeterminate = true,
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var downloadIcon = new FontIcon
        {
            FontFamily = (FontFamily)Application.Current.Resources["SymbolThemeFontFamily"],
            FontSize = 64,
            Glyph = "\uEBD3",
            Foreground = (Brush)Application.Current.Resources["AccentButtonBackground"],
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var statusText = new TextBlock
        {
            Text = "Connecting to Server",
            FontSize = 18,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var progressText = new TextBlock
        {
            Text = "Preparing download...",
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var panel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Spacing = 18
        };
        panel.Children.Add(downloadIcon);
        panel.Children.Add(statusText);
        panel.Children.Add(progressBar);
        panel.Children.Add(progressText);

        var cancelButton = IconMessageDialog.CreateButton(
            "Cancel", "\uE711", "AccentButtonStyle");
        cancelButton.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(cancelButton);

        var progressDialog = new ContentDialog
        {
            Content = panel,
            XamlRoot = App.MainWindow.Content.XamlRoot
        };
        IconMessageDialog.ApplyTheme(progressDialog);

        cancelButton.Click += (_, _) =>
        {
            cancellation.Cancel();
            progressDialog.Hide();
        };

        // Start showing the dialog without waiting for it to close.
        // Downloading continues asynchronously while the dialog is visible.
        Task<ContentDialogResult> dialogTask = progressDialog.ShowAsync().AsTask();

        try
        {
            Directory.CreateDirectory(downloadsFolder);

            using HttpResponseMessage response = await _httpClient.GetAsync(
                setupUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellation.Token);
            response.EnsureSuccessStatusCode();

            long? totalBytes = response.Content.Headers.ContentLength;
            progressBar.IsIndeterminate = !totalBytes.HasValue || totalBytes.Value <= 0;
            statusText.Text = "Downloading setup...";

            await using Stream source = await response.Content.ReadAsStreamAsync(
                cancellation.Token);
            await using (FileStream destination = new FileStream(
                downloadPath, FileMode.Create, FileAccess.Write,
                FileShare.None, 81920, useAsync: true))
            {
                byte[] buffer = new byte[81920];
                long downloadedBytes = 0;
                int bytesRead;

                while ((bytesRead = await source.ReadAsync(
                    buffer.AsMemory(), cancellation.Token)) > 0)
                {
                    await destination.WriteAsync(
                        buffer.AsMemory(0, bytesRead), cancellation.Token);
                    downloadedBytes += bytesRead;

                    double downloadedMB = downloadedBytes / 1048576.0;
                    if (totalBytes is > 0)
                    {
                        double percent = Math.Min(100,
                            downloadedBytes * 100.0 / totalBytes.Value);
                        progressBar.Value = percent;
                        progressText.Text =
                            $"{percent:F0}%  •  {downloadedMB:F1} MB / " +
                            $"{totalBytes.Value / 1048576.0:F1} MB";
                    }
                    else
                    {
                        progressText.Text = $"{downloadedMB:F1} MB downloaded";
                    }
                }

                await destination.FlushAsync(cancellation.Token);

                if (totalBytes.HasValue && downloadedBytes != totalBytes.Value)
                    throw new IOException("The download was incomplete.");
            }

            cancellation.Token.ThrowIfCancellationRequested();
            await VerifyInstallerAsync(downloadPath, expectedSetupHash, cancellation.Token);

            cancellation.Token.ThrowIfCancellationRequested();
            SavePendingInstaller(downloadPath, safeVersion, expectedSetupHash);
            statusText.Text = "Update is ready to install.";
            completed = true;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // User cancelled. Keep Lamina open.
        }
        catch (Exception ex)
        {
            statusText.Text = $"{ex.Message}";
        }
        finally
        {
            if (!completed && downloadPath != null)
            {
                try { File.Delete(downloadPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }

            // Close progress dialog before displaying another dialog or exiting.
            progressDialog.Hide();
            await dialogTask;
        }

        if (completed)
        {
            if (await ShowReadyToInstallDialogAsync())
            {
                try
                {
                    LaunchInstaller(downloadPath);
                    launched = true;
                }
                catch (Exception ex)
                {
                    await DisplayDialog("Update Failed", ex.Message);
                }
            }
        }

        if (launched)
        {
            Application.Current.Exit();
        }
        else if (!cancellation.IsCancellationRequested &&
                 statusText.Text.EndsWith("(×_×)", StringComparison.Ordinal))
        {
            await DisplayDialog("Update Failed", statusText.Text);
        }
    }

    private static Task<bool> ShowReadyToInstallDialogAsync() =>
        ShowIconPromptAsync(
            "\uE930",
            "Ready to Install Update?",
            "Install",
            "\uE896",
            "UpdateDialogButtonStyle",
            "Later",
            "\uE711",
            "DefaultButtonStyle");

    private static async Task<bool> ShowUpdateAvailableDialogAsync(string version) =>
        await ShowIconPromptAsync(
            "\uE752",
            $"v{version} is OUT NOW!",
            "Update",
            "\uE896",
            "UpdateDialogButtonStyle",
            "Close",
            "\uE711",
            "DefaultButtonStyle");

    private static async Task ShowUpdaterMessageDialogAsync(string glyph, string message)
    {
        await ShowIconPromptAsync(
            glyph,
            message.ToUpperInvariant(),
            "Close",
            "\uE711",
            "AccentButtonStyle");
    }

    private static async Task<bool> ShowIconPromptAsync(
        string iconGlyph,
        string message,
        string primaryText,
        string primaryGlyph,
        string primaryStyleKey,
        string? secondaryText = null,
        string? secondaryGlyph = null,
        string? secondaryStyleKey = null) =>
        await IconMessageDialog.ShowAsync(
            App.MainWindow.Content.XamlRoot,
            iconGlyph,
            message,
            primaryText,
            primaryGlyph,
            primaryStyleKey,
            secondaryText,
            secondaryGlyph,
            secondaryStyleKey) == ContentDialogResult.Primary;

    private async Task<bool> TryResumePendingUpdateAsync(Version? onlineLatestVersion)
    {
        var values = ApplicationData.Current.LocalSettings.Values;
        if (values[PendingInstallerFlagKey] is not bool isPending || !isPending)
            return false;

        string? fileName = values[PendingInstallerFileKey] as string;
        string? version = values[PendingInstallerVersionKey] as string;
        string? expectedHash = values[PendingInstallerHashKey] as string;
        if (string.IsNullOrWhiteSpace(fileName) ||
            string.IsNullOrWhiteSpace(version) ||
            string.IsNullOrWhiteSpace(expectedHash) ||
            expectedHash.Length != 64 ||
            !System.Text.RegularExpressions.Regex.IsMatch(expectedHash, @"\A[0-9a-fA-F]{64}\z") ||
            !Version.TryParse(version, out Version? pendingVersion) ||
            pendingVersion <= Version.Parse(CurrentAppVersion))
        {
            ClearPendingInstaller();
            return false;
        }

        if (onlineLatestVersion != null &&
            onlineLatestVersion.CompareTo(pendingVersion) != 0)
        {
            ClearPendingInstaller();
            return false;
        }

        string safeVersion = version.Trim().TrimStart('v', 'V');
        string expectedFileName = $"Lamina_{safeVersion}_Update.exe";
        if (!string.Equals(fileName, expectedFileName, StringComparison.OrdinalIgnoreCase))
        {
            ClearPendingInstaller();
            return false;
        }

        string path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads",
            expectedFileName);
        if (!File.Exists(path))
        {
            ClearPendingInstaller();
            return false;
        }

        try
        {
            await VerifyInstallerAsync(path, expectedHash, CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException
            or FormatException or UnauthorizedAccessException)
        {
            ClearPendingInstaller();
            return false;
        }

        if (await ShowReadyToInstallDialogAsync())
        {
            try
            {
                LaunchInstaller(path);
                ClearPendingInstaller();
                Application.Current.Exit();
            }
            catch (Exception ex)
            {
                await DisplayDialog("Update Failed", ex.Message);
            }
        }

        return true;
    }

    private static void SavePendingInstaller(string path, string version, string sha256)
    {
        var values = ApplicationData.Current.LocalSettings.Values;
        values[PendingInstallerFlagKey] = false;
        values[PendingInstallerFileKey] = Path.GetFileName(path);
        values[PendingInstallerVersionKey] = version.Trim().TrimStart('v', 'V');
        values[PendingInstallerHashKey] = sha256.ToUpperInvariant();
        values[PendingInstallerFlagKey] = true;
    }

    private static void ClearPendingInstaller()
    {
        var values = ApplicationData.Current.LocalSettings.Values;
        values.Remove(PendingInstallerFlagKey);
        values.Remove(PendingInstallerFileKey);
        values.Remove(PendingInstallerVersionKey);
        values.Remove(PendingInstallerHashKey);
    }

    private static void LaunchInstaller(string downloadPath)
    {
        Process? process = Process.Start(new ProcessStartInfo
        {
            FileName = downloadPath,
            WorkingDirectory = Path.GetDirectoryName(downloadPath)!,
            UseShellExecute = true
        });
        if (process == null)
            throw new InvalidOperationException("Couldn't Launch Setup. (×_×)");
    }

    private static async Task VerifyInstallerAsync(
        string path, string expectedSetupHash, CancellationToken cancellationToken)
    {
        await using (FileStream file = File.OpenRead(path))
        {
            byte[] header = new byte[2];
            int count = await file.ReadAsync(header.AsMemory(), cancellationToken);
            if (count != 2 || header[0] != 'M' || header[1] != 'Z')
                throw new InvalidDataException("The Downloaded File isn't an EXE. (×_×)");
        }

        byte[] actualHash;
        await using (FileStream hashStream = File.OpenRead(path))
        {
            actualHash = await SHA256.HashDataAsync(hashStream, cancellationToken);
        }

        byte[] expectedHash = Convert.FromHexString(expectedSetupHash);
        if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
            throw new InvalidDataException("SHA-256 Verification Failed. (×_×)");
    }

    private async Task DisplayDialog(string title, string content)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = title == "Update Failed" ? content.ToUpperInvariant() : "Searching for Latest Release.... ♪(´▽｀)\n\n" + content,
            CloseButtonText = "Close",
            CloseButtonStyle =
                (Style)Application.Current.Resources["AccentDismissDialogButtonStyle"],
            XamlRoot = App.MainWindow.Content.XamlRoot
        };
        IconMessageDialog.ApplyTheme(dialog);

        await dialog.ShowAsync();
    }


    public bool IsUpdateCheckEnabled
    {
        get => Windows.Storage.ApplicationData.Current.LocalSettings.Values["CheckForUpdatesOnStartup"] as bool? ?? true;
        set
        {
            Windows.Storage.ApplicationData.Current.LocalSettings.Values["CheckForUpdatesOnStartup"] = value;
            OnPropertyChanged(nameof(IsUpdateCheckEnabled));
        }
    }

    public bool IsSplashEnabled // Now you have the choice!
    {
        get
        {
            var localSettings = Windows.Storage.ApplicationData.Current.LocalSettings;
            return localSettings.Values["ShowSplash"] as bool? ?? true;
        }
        set
        {
            var localSettings = Windows.Storage.ApplicationData.Current.LocalSettings;
            localSettings.Values["ShowSplash"] = value;
            OnPropertyChanged(nameof(IsSplashEnabled));
        }
    }
}
