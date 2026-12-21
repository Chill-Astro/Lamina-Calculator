using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Threading.Tasks;

namespace Lamina.Helpers;

public static class IconMessageDialog
{
    public static async Task<ContentDialogResult> ShowAsync(
        XamlRoot xamlRoot,
        string iconGlyph,
        string message,
        string primaryText,
        string primaryGlyph,
        string primaryStyleKey,
        string? secondaryText = null,
        string? secondaryGlyph = null,
        string? secondaryStyleKey = null)
    {
        ElementTheme requestedTheme = GetRequestedTheme(xamlRoot);
        var content = new StackPanel
        {
            RequestedTheme = requestedTheme,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Spacing = 18
        };
        content.Children.Add(new FontIcon
        {
            FontFamily = (FontFamily)Application.Current.Resources["SymbolThemeFontFamily"],
            FontSize = 64,
            Glyph = iconGlyph,
            Foreground = GetAccentButtonBrush(requestedTheme),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        content.Children.Add(new TextBlock
        {
            Text = message,
            FontSize = 18,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        });

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 8
        };
        Button primaryButton = CreateButton(primaryText, primaryGlyph, primaryStyleKey);
        actions.Children.Add(primaryButton);

        Button? secondaryButton = null;
        if (!string.IsNullOrWhiteSpace(secondaryText) &&
            !string.IsNullOrWhiteSpace(secondaryGlyph) &&
            !string.IsNullOrWhiteSpace(secondaryStyleKey))
        {
            secondaryButton = CreateButton(
                secondaryText, secondaryGlyph, secondaryStyleKey);
            actions.Children.Add(secondaryButton);
        }
        content.Children.Add(actions);

        var dialog = new ContentDialog
        {
            Content = content,
            XamlRoot = xamlRoot,
            RequestedTheme = requestedTheme
        };
        ContentDialogPositionTracker.Track(dialog);

        ContentDialogResult result = ContentDialogResult.None;
        primaryButton.Click += (_, _) =>
        {
            result = ContentDialogResult.Primary;
            dialog.Hide();
        };
        if (secondaryButton != null)
        {
            secondaryButton.Click += (_, _) =>
            {
                result = ContentDialogResult.Secondary;
                dialog.Hide();
            };
        }

        await dialog.ShowAsync();
        return result;
    }

    public static void ApplyTheme(ContentDialog dialog)
    {
        ContentDialogPositionTracker.Track(dialog);
        ElementTheme requestedTheme = GetRequestedTheme(dialog.XamlRoot);
        dialog.RequestedTheme = requestedTheme;
        if (dialog.Content is FrameworkElement content)
            content.RequestedTheme = requestedTheme;
    }

    private static ElementTheme GetRequestedTheme(XamlRoot? xamlRoot)
    {
        if (xamlRoot?.Content is not FrameworkElement rootElement)
            return ElementTheme.Default;

        if (rootElement.RequestedTheme != ElementTheme.Default)
            return rootElement.RequestedTheme;

        return rootElement.ActualTheme == ElementTheme.Light
            ? ElementTheme.Light
            : ElementTheme.Dark;
    }

    private static Brush GetAccentButtonBrush(ElementTheme requestedTheme)
    {
        string themeKey = requestedTheme switch
        {
            ElementTheme.Light => "Light",
            ElementTheme.Dark => "Dark",
            _ => Application.Current.RequestedTheme == ApplicationTheme.Light ? "Light" : "Dark"
        };

        if (Application.Current.Resources.ThemeDictionaries[themeKey] is ResourceDictionary themeDictionary &&
            themeDictionary.ContainsKey("AccentButtonBackground") &&
            themeDictionary["AccentButtonBackground"] is Brush themeBrush)
        {
            return themeBrush;
        }

        return (Brush)Application.Current.Resources["AccentButtonBackground"];
    }

    public static Brush GetAccentButtonBrushForRoot(XamlRoot xamlRoot)
    {
        return GetAccentButtonBrush(GetRequestedTheme(xamlRoot));
    }

    public static Button CreateButton(string text, string glyph, string styleKey)
    {
        var buttonContent = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 8
        };
        var glyphIcon = new FontIcon
        {
            FontFamily = (FontFamily)Application.Current.Resources["SymbolThemeFontFamily"],
            FontSize = 16,
            Width = 16,
            Height = 16,
            Glyph = glyph,
            VerticalAlignment = VerticalAlignment.Center
        };
        var label = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Text = text
        };
        buttonContent.Children.Add(glyphIcon);
        buttonContent.Children.Add(label);

        var button = new Button
        {
            Style = (Style)Application.Current.Resources[styleKey],
            MinWidth = 130,
            Content = buttonContent
        };
        void SyncContentForeground()
        {
            glyphIcon.Foreground = button.Foreground;
            label.Foreground = button.Foreground;
        }

        button.Loaded += (_, _) => SyncContentForeground();
        button.ActualThemeChanged += (_, _) => SyncContentForeground();
        return button;
    }
}
