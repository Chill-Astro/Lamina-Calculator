using CommunityToolkit.Mvvm.ComponentModel;
using Lamina.Contracts.Services;
using Lamina.Helpers;
using Microsoft.UI.Xaml;

namespace Lamina.ViewModels;

public partial class OnboardingViewModel : ObservableRecipient // The BEAUTIFUL Onboarding Experience's 2nd Backend Code. (srsly)
{
    private readonly IMicaService _micaService;

    [ObservableProperty]
    private int _selectedBackdropIndex;

    [ObservableProperty]
    private int _selectedDefaultCalculatorIndex;

    [ObservableProperty]
    private bool _isBackdropCardDisabled;

    [ObservableProperty]
    private bool _isRememberLastOpened;

    public OnboardingViewModel(IMicaService micaService)
    {
        _micaService = micaService;

        // Check Windows version and handle Windows 10 restrictions
        bool isWindows10 = Services.WindowsVersionService.IsWindows10();
        IsBackdropCardDisabled = isWindows10;

        // App startup has already loaded and applied the saved backdrop.
        _selectedBackdropIndex = _micaService.CurrentBackdropIndex;
        _selectedDefaultCalculatorIndex = DefaultCalculatorPreference.GetIndex();
        _isRememberLastOpened = DefaultCalculatorPreference.GetRememberLastOpened();
    }

    partial void OnSelectedDefaultCalculatorIndexChanged(int value) =>
        DefaultCalculatorPreference.SetIndex(value);

    partial void OnIsRememberLastOpenedChanged(bool value) =>
        DefaultCalculatorPreference.SetRememberLastOpened(value);

    partial void OnSelectedBackdropIndexChanged(int value) // Backdrop Switch in Slide 2 on "Customise" Screen.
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

    // Property for the ToggleSwitch in Slide 2
    public bool IsUpdateCheckEnabled
    {
        get => Windows.Storage.ApplicationData.Current.LocalSettings.Values["CheckForUpdatesOnStartup"] as bool? ?? true;
        set
        {
            Windows.Storage.ApplicationData.Current.LocalSettings.Values["CheckForUpdatesOnStartup"] = value;
            OnPropertyChanged(nameof(IsUpdateCheckEnabled));
        }
    }

    public bool IsSplashEnabled // No
    {
        get => Windows.Storage.ApplicationData.Current.LocalSettings.Values["ShowSplash"] as bool? ?? true;
        set
        {
            Windows.Storage.ApplicationData.Current.LocalSettings.Values["ShowSplash"] = value;
            OnPropertyChanged(nameof(IsSplashEnabled));
        }
    }

    public int SelectedThemeIndex // Boring Stuff that manipulates the Data in Settings.
    {
        get => (int)App.GetService<IThemeSelectorService>().Theme;
        set
        {
            _ = App.GetService<IThemeSelectorService>().SetThemeAsync((ElementTheme)value);
            OnPropertyChanged(nameof(SelectedThemeIndex));
        }
    }
}
