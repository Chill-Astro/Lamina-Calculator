using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;

namespace Lamina.Helpers;

public static class ScriptieResultDialog
{
    public static async Task ShowAsync(XamlRoot xamlRoot, string heading, string value, bool isSuccess)
    {
        var content = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Spacing = 18
        };

        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot,
            Content = content
        };

        if (isSuccess)
        {
            content.Children.Add(new TextBlock
            {
                Text = heading.Trim().TrimEnd('=', ':', ' ').ToUpperInvariant(),
                FontSize = 20,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            });
            content.Children.Add(new TextBlock
            {
                Text = value.ToUpperInvariant(),
                FontSize = 36,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true
            });

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 8
            };
            var copy = IconMessageDialog.CreateButton("Copy", "\uE8C8", "AccentButtonStyle");
            copy.Click += (_, _) =>
            {
                var data = new DataPackage();
                data.SetText(value);
                Clipboard.SetContent(data);
            };
            actions.Children.Add(copy);
            actions.Children.Add(CreateCloseButton(dialog));
            content.Children.Add(actions);
        }
        else
        {
            content.Children.Add(new FontIcon
            {
                FontFamily = (FontFamily)Application.Current.Resources["SymbolThemeFontFamily"],
                FontSize = 64,
                Glyph = "\uEA39",
                Foreground = IconMessageDialog.GetAccentButtonBrushForRoot(xamlRoot),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            content.Children.Add(new TextBlock
            {
                Text = value.ToUpperInvariant(),
                FontSize = 18,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            });
            content.Children.Add(CreateCloseButton(dialog));
        }

        IconMessageDialog.ApplyTheme(dialog);
        await dialog.ShowAsync();
    }

    public static async Task ShowRowsAsync(
        XamlRoot xamlRoot,
        string heading,
        IReadOnlyList<string> rows,
        string copyText)
    {
        var content = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Spacing = 18
        };
        content.Children.Add(new TextBlock
        {
            Text = heading.Trim().ToUpperInvariant(),
            FontSize = 20,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        });

        var values = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Spacing = 8
        };
        foreach (string row in rows)
        {
            values.Children.Add(new TextBlock
            {
                Text = row.ToUpperInvariant(),
                FontSize = 24,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                IsTextSelectionEnabled = true
            });
        }
        content.Children.Add(values);

        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot,
            Content = content
        };
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 8
        };
        var copy = IconMessageDialog.CreateButton("Copy", "\uE8C8", "AccentButtonStyle");
        copy.Click += (_, _) =>
        {
            var data = new DataPackage();
            data.SetText(copyText);
            Clipboard.SetContent(data);
        };
        actions.Children.Add(copy);
        actions.Children.Add(CreateCloseButton(dialog));
        content.Children.Add(actions);

        IconMessageDialog.ApplyTheme(dialog);
        await dialog.ShowAsync();
    }

    private static Button CreateCloseButton(ContentDialog dialog)
    {
        var close = IconMessageDialog.CreateButton("Close", "\uE711", "AccentButtonStyle");
        close.HorizontalAlignment = HorizontalAlignment.Center;
        close.Click += (_, _) => dialog.Hide();
        return close;
    }
}
