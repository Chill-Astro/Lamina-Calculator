using Lamina.ViewModels;
using Lamina.Contracts.Services;
using Lamina.Helpers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;
using System.Text.Json;

namespace Lamina.Views;

public sealed partial class ShellPage : Page
{
    public ShellViewModel ViewModel { get; }
    private static bool _startupUpdateCheckStarted;

    public ShellPage(ShellViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();

        ViewModel.NavigationService.Frame = NavigationFrame;
        ViewModel.NavigationViewService.Initialize(NavigationViewControl);

        App.MainWindow.ExtendsContentIntoTitleBar = true;
        App.MainWindow.SetTitleBar(AppTitleBar);
        AppTitleBarText.Text = "Lamina ✦";

        // Start on the default Calculator
        ViewModel.NavigationService.NavigateTo(typeof(CalculatorViewModel).FullName);

        RefreshImportedList();
        App.MainWindow.Activated += MainWindow_Activated;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        TitleBarHelper.UpdateTitleBar(RequestedTheme);
        KeyboardAccelerators.Add(BuildKeyboardAccelerator(VirtualKey.Left, VirtualKeyModifiers.Menu));
        KeyboardAccelerators.Add(BuildKeyboardAccelerator(VirtualKey.GoBack));

        if (!_startupUpdateCheckStarted)
        {
            _startupUpdateCheckStarted = true;
            await App.GetService<SettingsViewModel>().CheckForUpdatesOnStartupAsync();
        }
    }

    private void MainWindow_Activated(object sender, WindowActivatedEventArgs args)
    {
        App.AppTitlebar = AppTitleBarText as UIElement;
    }

    private void NavigationViewControl_DisplayModeChanged(NavigationView sender, NavigationViewDisplayModeChangedEventArgs args)
    {
        AppTitleBar.Margin = new Thickness()
        {
            Left = sender.CompactPaneLength * (sender.DisplayMode == NavigationViewDisplayMode.Minimal ? 2 : 1),
            Top = AppTitleBar.Margin.Top,
            Right = AppTitleBar.Margin.Right,
            Bottom = AppTitleBar.Margin.Bottom
        };
    }

    // Handles sidebar item selection
    private void NavigationViewControl_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer != null)
        {
            var tag = args.InvokedItemContainer.Tag?.ToString();

            // Logic for navigating to the Manager
            if (tag == "DyNamoManager")
            {
                NavigationFrame.Navigate(typeof(DyNamoMangerPage));
            }
        }
    }

    public async void OnAddScriptieTapped(object sender, TappedRoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        var hwnd = WindowNative.GetWindowHandle(App.MainWindow);
        InitializeWithWindow.Initialize(picker, hwnd);

        picker.FileTypeFilter.Add(".lamina");
        picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;

        var file = await picker.PickSingleFileAsync();
        if (file == null)
            return;

        try
        {
            string json = await FileIO.ReadTextAsync(file);
            var importedScript = JsonSerializer.Deserialize<LaminaScript>(json);
            string? name = importedScript?.Metadata?.Name?.Trim();
            string? author = importedScript?.Metadata?.Author?.Trim();
            if (importedScript?.Metadata == null ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(author))
            {
                await ShowScriptieImportDialogAsync("\uEA39", "Import Failed!");
                return;
            }

            var localFolder = ApplicationData.Current.LocalFolder;
            var folder = await localFolder.CreateFolderAsync("Scripties", CreationCollisionOption.OpenIfExists);
            var installedFiles = await folder.GetFilesAsync();
            StorageFile? duplicateFile = null;

            foreach (StorageFile installedFile in installedFiles)
            {
                if (!installedFile.FileType.Equals(".lamina", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    string installedJson = await FileIO.ReadTextAsync(installedFile);
                    var installedScript = JsonSerializer.Deserialize<LaminaScript>(installedJson);
                    bool sameIdentity = string.Equals(installedScript?.Metadata?.Name?.Trim(), name,
                            StringComparison.OrdinalIgnoreCase)
                        && string.Equals(installedScript?.Metadata?.Author?.Trim(), author,
                            StringComparison.OrdinalIgnoreCase);

                    if (sameIdentity || string.Equals(installedFile.Name, file.Name,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        duplicateFile = installedFile;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Couldn't inspect imported scriptie '{installedFile.Name}': {ex.Message}");
                }
            }

            if (duplicateFile != null &&
                await ShowOverwriteScriptieDialogAsync(name, author) != ContentDialogResult.Primary)
            {
                return;
            }

            string destinationName = duplicateFile?.Name ?? file.Name;
            await file.CopyAsync(folder, destinationName, NameCollisionOption.ReplaceExisting);

            RefreshImportedList();

            await ShowScriptieImportDialogAsync(
                "\uE930",
                $"\"{name}\" by \"{author}\" Installed Successfully!");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Scriptie import failed: {ex}");
            await ShowScriptieImportDialogAsync("\uEA39", "Import Failed!");
        }
    }

    private async Task ShowScriptieImportDialogAsync(string glyph, string message)
    {
        await IconMessageDialog.ShowAsync(
            App.MainWindow.Content.XamlRoot,
            glyph,
            message,
            "Close",
            "\uE711",
            "AccentButtonStyle");
    }

    private async Task<ContentDialogResult> ShowOverwriteScriptieDialogAsync(
        string name, string author)
    {
        return await IconMessageDialog.ShowAsync(
            App.MainWindow.Content.XamlRoot,
            "\uE7BA",
            $"Overwrite \"{name}\" by \"{author}\"?",
            "Overwrite",
            "\uF463",
            "UpdateDialogButtonStyle",
            "Cancel",
            "\uE711",
            "DefaultButtonStyle");
    }

    public async void RefreshImportedList()
    {
        try
        {
            var localFolder = ApplicationData.Current.LocalFolder;
            var folder = await localFolder.CreateFolderAsync("Scripties", CreationCollisionOption.OpenIfExists);
            var files = await folder.GetFilesAsync();

            int headerIndex = NavigationViewControl.MenuItems.IndexOf(ImportedHeader);
            int addButtonIndex = NavigationViewControl.MenuItems.IndexOf(AddScriptieButton);

            if (headerIndex == -1 || addButtonIndex == -1)
            {
                if (NavigationFrame.Content is DyNamoMangerPage currentManager)
                    currentManager.LoadScripties();
                return;
            }

            // Clear dynamic items
            int itemsToRemove = addButtonIndex - headerIndex - 1;
            for (int i = 0; i < itemsToRemove; i++)
            {
                NavigationViewControl.MenuItems.RemoveAt(headerIndex + 1);
            }

            int currentInjectionIndex = headerIndex + 1;
            foreach (var file in files)
            {
                if (!file.FileType.Equals(".lamina", StringComparison.OrdinalIgnoreCase)) continue;

                string json = await FileIO.ReadTextAsync(file);
                var script = JsonSerializer.Deserialize<LaminaScript>(json);
                string displayName = script?.Metadata?.Name ?? file.DisplayName.Replace(".lamina", "");

                var newItem = new NavigationViewItem()
                {
                    Content = displayName,
                    Icon = new FontIcon
                    {
                        Glyph = "\uEA86",
                        FontFamily = (Microsoft.UI.Xaml.Media.FontFamily)Application.Current.Resources["SymbolThemeFontFamily"]
                    },
                    Tag = file.Path
                };

                // Context Menu
                var flyout = new MenuFlyout();
                var removeMenuItem = new MenuFlyoutItem { Text = "Remove", Icon = new SymbolIcon(Symbol.Delete) };
                removeMenuItem.Click += async (s, e) =>
                {
                    await DyNamoMangerPage.ConfirmAndRemoveScriptieAsync(
                        file.Path, displayName, App.MainWindow.Content.XamlRoot);
                };

                flyout.Items.Add(removeMenuItem);
                newItem.ContextFlyout = flyout;

                newItem.Tapped += (s, e) => {
                    NavigationFrame.Navigate(typeof(DyNamoPage), file.Path);
                };

                NavigationViewControl.MenuItems.Insert(currentInjectionIndex, newItem);
                currentInjectionIndex++;
            }

            if (NavigationFrame.Content is DyNamoMangerPage manager)
                manager.LoadScripties();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Dynamo Refresh Error: {ex.Message}");
        }
    }

    private static KeyboardAccelerator BuildKeyboardAccelerator(VirtualKey key, VirtualKeyModifiers? modifiers = null)
    {
        var keyboardAccelerator = new KeyboardAccelerator() { Key = key };
        if (modifiers.HasValue) keyboardAccelerator.Modifiers = modifiers.Value;
        keyboardAccelerator.Invoked += OnKeyboardAcceleratorInvoked;
        return keyboardAccelerator;
    }

    private static void OnKeyboardAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        var navigationService = App.GetService<INavigationService>();
        args.Handled = navigationService.GoBack();
    }
}
