using Lamina;
using Lamina.Contracts.Services;
using Lamina.Helpers;
using Microsoft.UI.Xaml;

namespace Lamina.Services;

public class ThemeSelectorService : IThemeSelectorService
{
    private const string SettingsKey = "AppBackgroundRequestedTheme";

    public ElementTheme Theme { get; set; } = ElementTheme.Default;

    private readonly ILocalSettingsService _localSettingsService;

    public ThemeSelectorService(ILocalSettingsService localSettingsService)
    {
        _localSettingsService = localSettingsService;
    }

    public async Task InitializeAsync()
    {
        Theme = await LoadThemeFromSettingsAsync();
        await Task.CompletedTask;
    }

    public async Task SetThemeAsync(ElementTheme theme)
    {
        Theme = theme;

        await SetRequestedThemeAsync();
        await SaveThemeInSettingsAsync(Theme);
    }

    public async Task SetRequestedThemeAsync()
    {
        if (App.MainWindow.Content is FrameworkElement rootElement)
        {
            rootElement.RequestedTheme = Theme;

            TitleBarHelper.UpdateTitleBar(Theme);
        }

        await Task.CompletedTask;
    }

    private async Task<ElementTheme> LoadThemeFromSettingsAsync()
    {
        // Themes are saved as their numeric enum value. Read that format first so
        // newly opened Lamina windows use the same explicit theme as the current one.
        try
        {
            ElementTheme savedTheme = await _localSettingsService.ReadSettingAsync<ElementTheme>(SettingsKey);
            if (Enum.IsDefined(typeof(ElementTheme), savedTheme))
                return savedTheme;
        }
        catch (System.Text.Json.JsonException)
        {
            // Older settings may have stored the enum name as a JSON string.
        }

        try
        {
            string? themeName = await _localSettingsService.ReadSettingAsync<string>(SettingsKey);
            if (Enum.TryParse(themeName, out ElementTheme legacyTheme) &&
                Enum.IsDefined(typeof(ElementTheme), legacyTheme))
            {
                return legacyTheme;
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // Invalid or missing settings fall back to the system theme.
        }

        return ElementTheme.Default;
    }

    private async Task SaveThemeInSettingsAsync(ElementTheme theme)
    {
        await _localSettingsService.SaveSettingAsync(SettingsKey, theme.ToString());
    }
}
