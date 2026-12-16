using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Lamina.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Storage;

namespace Lamina.Views;

// Information Obtained from the .lamina file
public class LaminaScript
{
    public Metadata Metadata { get; set; }
    public UIConfig UI { get; set; }
    public LogicConfig Logic { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string FilePath { get; set; }
}

public class Metadata { public string Name { get; set; } public string Author { get; set; } public string Version { get; set; } public string Description { get; set; } public string Repo { get; set; } }
public class UIConfig { public string Formula { get; set; } public List<InputItem> Inputs { get; set; } }
public class InputItem { public string Label { get; set; } public string Key { get; set; } public string Header { get; set; } public string Placeholder { get; set; } }
public class LogicConfig { public string Output { get; set; } public string Error { get; set; } }

// TECHNOLOGIA
public sealed partial class DyNamoMangerPage : Page
{
    public DyNamoMangerPage()
    {
        this.InitializeComponent();
        this.Loaded += (s, e) => LoadScripties();
    }

    public async void LoadScripties()
    {
        try
        {
            StorageFolder localFolder = ApplicationData.Current.LocalFolder;
            StorageFolder scriptiesFolder = await localFolder.CreateFolderAsync("Scripties", CreationCollisionOption.OpenIfExists);

            var files = await scriptiesFolder.GetFilesAsync();
            var list = new List<LaminaScript>();

            foreach (var file in files)
            {
                if (file.FileType.Equals(".lamina", StringComparison.OrdinalIgnoreCase))
                {
                    string json = await FileIO.ReadTextAsync(file);
                    var script = JsonSerializer.Deserialize<LaminaScript>(json);
                    if (script != null)
                    {
                        script.FilePath = file.Path;
                        list.Add(script);
                    }
                }
            }

            ScriptieList.ItemsSource = list;

            // Empty State Logic
            bool isEmpty = list.Count == 0;
            EmptyStateText.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
            ScriptieList.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Dynamo Manager Error: {ex.Message}");
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is LaminaScript script)
        {
            await ConfirmAndRemoveScriptieAsync(
                script.FilePath,
                script.Metadata?.Name ?? System.IO.Path.GetFileNameWithoutExtension(script.FilePath),
                this.XamlRoot);
        }
    }

    public static async Task<bool> ConfirmAndRemoveScriptieAsync(
        string filePath, string scriptName, XamlRoot xamlRoot)
    {
        ContentDialogResult result = await IconMessageDialog.ShowAsync(
            xamlRoot,
            "\uECC9",
            $"Strike off \"{scriptName}\"?",
            "Remove",
            "\uE74D",
            "UpdateDialogButtonStyle",
            "Cancel",
            "\uE711",
            "DefaultButtonStyle");

        if (result != ContentDialogResult.Primary)
            return false;

        try
        {
            StorageFile file = await StorageFile.GetFileFromPathAsync(filePath);
            await file.DeleteAsync();

            if (App.MainWindow.Content is ShellPage shell)
                shell.RefreshImportedList();

            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Scriptie removal failed: {ex.Message}");
            return false;
        }
    }

    // ADs to get into the Chill-Astro's FOSS Walled Garden
    private async void Repo_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string url && !string.IsNullOrWhiteSpace(url))
        {
            await Windows.System.Launcher.LaunchUriAsync(new Uri(url));
        }
    }

    private async void Contribute_Click(object sender, RoutedEventArgs e)
    {
        await Windows.System.Launcher.LaunchUriAsync(new Uri("https://github.com/Chill-Astro/Lamina-Module-Template"));
    }

    private async void Download_Click(object sender, RoutedEventArgs e)
    {        
        await Windows.System.Launcher.LaunchUriAsync(new Uri("https://chill-astro.github.io/lamina-modules-repo/"));
    }

    // TECHNOLOGIA of DRY (Don't Repeat Yourself) - Reuse the Add Scriptie logic from ShellPage
    private void Add_Click(object sender, RoutedEventArgs e)
    {
        (App.MainWindow.Content as ShellPage)?.OnAddScriptieTapped(null, null);
    }
}
