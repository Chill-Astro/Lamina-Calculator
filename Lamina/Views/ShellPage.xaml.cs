using Lamina.ViewModels;
using Lamina.Contracts.Services;
using Lamina.Helpers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;
using System.Text.Json;
using System;

namespace Lamina.Views;

public sealed partial class ShellPage : Page
{
    public ShellViewModel ViewModel { get; }
    private static bool _startupUpdateCheckStarted;
    private bool _isHistorySheetOpen;
    private bool _isHistorySheetClosing;
    private bool _historySheetCanGrow;
    private Action _historySheetClosed;
    private bool _isCenteredPopupOpen;
    private Action _centeredPopupClosed;
    private ContentDialog _centeredPopupDialog;

    public ShellPage(ShellViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();

        ViewModel.NavigationService.Frame = NavigationFrame;
        ViewModel.NavigationViewService.Initialize(NavigationViewControl);

        App.MainWindow.ExtendsContentIntoTitleBar = true;
        App.MainWindow.SetTitleBar(AppTitleBar);
        AppTitleBarText.Text = "Lamina ✦";

        SetDefaultCalculatorOrder(DefaultCalculatorPreference.GetIndex());

        string defaultPageKey = DefaultCalculatorPreference.GetIndex() == 1
            ? typeof(AdvancedCalculatorViewModel).FullName!
            : typeof(CalculatorViewModel).FullName!;
        string? lastPageKey = DefaultCalculatorPreference.GetRememberLastOpened()
            ? DefaultCalculatorPreference.GetLastPageKey()
            : null;
        bool resumedLastPage = false;
        if (!string.IsNullOrWhiteSpace(lastPageKey))
        {
            try
            {
                resumedLastPage = ViewModel.NavigationService.NavigateTo(lastPageKey);
            }
            catch (ArgumentException)
            {
                // An old or removed page key should fall back to the selected default.
            }
        }

        if (!resumedLastPage)
            ViewModel.NavigationService.NavigateTo(defaultPageKey);

        RefreshImportedList();
        App.MainWindow.Activated += MainWindow_Activated;
    }

    public void SetDefaultCalculatorOrder(int defaultCalculatorIndex)
    {
        var menuItems = ViewModel.NavigationViewService.MenuItems;
        if (menuItems == null)
            return;

        menuItems.Remove(BasicCalculatorItem);
        menuItems.Remove(AdvancedCalculatorItem);

        int insertIndex = menuItems.IndexOf(CalculatorsHeader) + 1;
        NavigationViewItem first = defaultCalculatorIndex == 1
            ? AdvancedCalculatorItem
            : BasicCalculatorItem;
        NavigationViewItem second = defaultCalculatorIndex == 1
            ? BasicCalculatorItem
            : AdvancedCalculatorItem;

        menuItems.Insert(insertIndex, first);
        menuItems.Insert(insertIndex + 1, second);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        TitleBarHelper.UpdateTitleBar(RequestedTheme);
        KeyboardAccelerators.Add(BuildKeyboardAccelerator(VirtualKey.Left, VirtualKeyModifiers.Menu));
        KeyboardAccelerators.Add(BuildKeyboardAccelerator(VirtualKey.GoBack));

        await App.ProcessPendingScriptieFilesAsync(this);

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

    public bool ShowHistorySheet(FrameworkElement content, Action closed, Action<Action> attachCloseHandler = null, bool canGrow = false)
    {
        if (_isHistorySheetOpen) return false;

        _isHistorySheetOpen = true;
        _isHistorySheetClosing = false;
        _historySheetCanGrow = canGrow;
        _historySheetClosed = closed;
        HistorySheetPanel.Height = canGrow
            ? Math.Min(600, Math.Max(420, ShellRoot.ActualHeight - 160))
            : 420;
        HistorySheetPanel.Width = Math.Min(520, ShellRoot.ActualWidth);
        content.Height = HistorySheetPanel.Height - 32;
        content.Width = Math.Max(0, HistorySheetPanel.Width - 40);
        attachCloseHandler?.Invoke(CloseHistorySheet);
        HistorySheetContentHost.Content = content;
        HistorySheetTransform.Y = Math.Max(HistorySheetPanel.ActualHeight, 420);
        HistorySheetOverlay.Visibility = Visibility.Visible;
        HistorySheetOverlay.IsHitTestVisible = true;
        AnimateHistorySheet(0, closeWhenComplete: false);
        return true;
    }

    public void CloseHistorySheet()
    {
        if (!_isHistorySheetOpen || _isHistorySheetClosing) return;

        _isHistorySheetClosing = true;
        AnimateHistorySheet(Math.Max(HistorySheetPanel.ActualHeight, 420), closeWhenComplete: true);
    }

    private void AnimateHistorySheet(double toY, bool closeWhenComplete)
    {
        var animation = new DoubleAnimation
        {
            From = HistorySheetTransform.Y,
            To = toY,
            Duration = new Duration(TimeSpan.FromMilliseconds(260)),
            EasingFunction = new CubicEase
            {
                EasingMode = closeWhenComplete ? EasingMode.EaseIn : EasingMode.EaseOut
            }
        };
        Storyboard.SetTarget(animation, HistorySheetTransform);
        Storyboard.SetTargetProperty(animation, "Y");

        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        if (closeWhenComplete)
        {
            storyboard.Completed += (sender, args) =>
            {
                HistorySheetOverlay.Visibility = Visibility.Collapsed;
                HistorySheetOverlay.IsHitTestVisible = false;
                HistorySheetContentHost.Content = null;
                _isHistorySheetOpen = false;
                _isHistorySheetClosing = false;
                _historySheetCanGrow = false;
                var closed = _historySheetClosed;
                _historySheetClosed = null;
                closed?.Invoke();
            };
        }
        storyboard.Begin();
    }

    private void HistorySheetBackdrop_Tapped(object sender, TappedRoutedEventArgs e) => CloseHistorySheet();

    private void ShellRoot_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_isHistorySheetOpen)
        {
            if (_historySheetCanGrow)
            {
                HistorySheetPanel.Height = Math.Min(600, Math.Max(420, e.NewSize.Height - 160));
                if (HistorySheetContentHost.Content is FrameworkElement sheetContent)
                {
                    sheetContent.Height = HistorySheetPanel.Height - 32;
                }
            }
            HistorySheetPanel.Width = Math.Min(520, e.NewSize.Width);
            if (HistorySheetContentHost.Content is FrameworkElement historyContent)
            {
                historyContent.Width = Math.Max(0, HistorySheetPanel.Width - 40);
            }
        }

    }

    private void ShellPage_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_isCenteredPopupOpen && e.Key == VirtualKey.Escape)
        {
            CloseCenteredPopup();
            e.Handled = true;
            return;
        }

        if (_isHistorySheetOpen && e.Key == VirtualKey.Escape)
        {
            CloseHistorySheet();
            e.Handled = true;
        }
    }

    public bool ShowCenteredPopup(FrameworkElement content, Action closed, Action<Action> attachCloseHandler = null)
    {
        if (_isCenteredPopupOpen) return false;

        _isCenteredPopupOpen = true;
        _centeredPopupClosed = closed;
        _centeredPopupDialog = new ContentDialog
        {
            Content = content,
            XamlRoot = App.MainWindow.Content.XamlRoot
        };
        IconMessageDialog.ApplyTheme(_centeredPopupDialog);
        attachCloseHandler?.Invoke(CloseCenteredPopup);
        _centeredPopupDialog.Closed += (sender, args) =>
        {
            _isCenteredPopupOpen = false;
            _centeredPopupDialog = null;
            var onClosed = _centeredPopupClosed;
            _centeredPopupClosed = null;
            onClosed?.Invoke();
        };
        _ = _centeredPopupDialog.ShowAsync();
        return true;
    }

    private void CloseCenteredPopup()
    {
        if (!_isCenteredPopupOpen) return;
        _centeredPopupDialog?.Hide();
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

        await ImportScriptieFileAsync(file);
    }

    public async Task ImportScriptieFileAsync(StorageFile file)
    {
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

                    if (sameIdentity)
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

            if (duplicateFile != null)
            {
                await file.CopyAsync(folder, duplicateFile.Name, NameCollisionOption.ReplaceExisting);
            }
            else
            {
                // A filename collision does not make two modules the same; keep both installed.
                await file.CopyAsync(folder, file.Name, NameCollisionOption.GenerateUniqueName);
            }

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
            glyph == "\uEA39" ? message.ToUpperInvariant() : message,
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
