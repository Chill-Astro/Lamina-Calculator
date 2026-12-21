using Windows.Storage;

namespace Lamina.Helpers;

public static class DefaultCalculatorPreference
{
    private const string DefaultCalculatorIndexKey = "DefaultCalculatorIndex";
    private const string RememberLastOpenedKey = "RememberLastOpened";
    public const string LastPageKey = "LastMainPageKey";

    public static int GetIndex()
    {
        int index = ApplicationData.Current.LocalSettings.Values[DefaultCalculatorIndexKey] as int? ?? 0;
        return index == 1 ? 1 : 0;
    }

    public static void SetIndex(int index)
    {
        ApplicationData.Current.LocalSettings.Values[DefaultCalculatorIndexKey] = index == 1 ? 1 : 0;
    }

    public static bool GetRememberLastOpened() =>
        ApplicationData.Current.LocalSettings.Values[RememberLastOpenedKey] as bool? ?? false;

    public static void SetRememberLastOpened(bool value)
    {
        var values = ApplicationData.Current.LocalSettings.Values;
        values[RememberLastOpenedKey] = value;
        if (!value)
            values.Remove(LastPageKey);
    }

    public static string? GetLastPageKey() =>
        ApplicationData.Current.LocalSettings.Values[LastPageKey] as string;
}
