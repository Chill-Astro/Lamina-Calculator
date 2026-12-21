using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Numerics;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;

namespace Lamina.Helpers;

/// <summary>
/// Keeps an open ContentDialog centered when its XamlRoot changes size.
/// WinUI 3 does not consistently reposition an already-open dialog after a
/// desktop window is resized, so this applies the missing offset in-place.
/// </summary>
public static class ContentDialogPositionTracker
{
    private static readonly HashSet<ContentDialog> TrackedDialogs = new();

    public static void Track(ContentDialog dialog)
    {
        if (!TrackedDialogs.Add(dialog))
            return;

        XamlRoot? root = dialog.XamlRoot;
        if (root?.Content is not FrameworkElement rootElement)
        {
            TrackedDialogs.Remove(dialog);
            return;
        }

        void Recenter()
        {
            if (dialog.XamlRoot != root || dialog.ActualWidth <= 0 || dialog.ActualHeight <= 0 ||
                rootElement.ActualWidth <= 0 || rootElement.ActualHeight <= 0)
                return;

            try
            {
                var origin = dialog.TransformToVisual(rootElement).TransformPoint(new Windows.Foundation.Point(0, 0));
                double dx = rootElement.ActualWidth / 2 - (origin.X + dialog.ActualWidth / 2);
                double dy = rootElement.ActualHeight / 2 - (origin.Y + dialog.ActualHeight / 2);
                var current = dialog.Translation;
                dialog.Translation = new Vector3((float)(current.X + dx), (float)(current.Y + dy), current.Z);
            }
            catch (InvalidOperationException)
            {
                // The dialog can be briefly disconnected while its popup opens or closes.
            }
        }

        void QueueRecenter()
        {
            Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()?.TryEnqueue(
                Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                Recenter);
        }

        void RefreshTheme()
        {
            ElementTheme theme = rootElement.ActualTheme;
            dialog.RequestedTheme = theme;
            if (dialog.Content is FrameworkElement content)
                content.RequestedTheme = theme;

            UpdateAccentIcons(dialog.Content as DependencyObject, insideButton: false, root);
            RefreshButtonContentColors(dialog.Content as DependencyObject);
        }

        void QueueThemeRefresh()
        {
            Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()?.TryEnqueue(
                Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                RefreshTheme);
        }

        root.Changed += Root_Changed;
        rootElement.ActualThemeChanged += Root_ActualThemeChanged;
        dialog.Loaded += Dialog_Loaded;
        dialog.Closed += Dialog_Closed;

        void Root_Changed(XamlRoot sender, XamlRootChangedEventArgs args) => QueueRecenter();
        void Root_ActualThemeChanged(FrameworkElement sender, object args) => QueueThemeRefresh();
        void Dialog_Loaded(object sender, RoutedEventArgs args)
        {
            QueueRecenter();
            QueueThemeRefresh();
        }
        void Dialog_Closed(ContentDialog sender, ContentDialogClosedEventArgs args)
        {
            root.Changed -= Root_Changed;
            rootElement.ActualThemeChanged -= Root_ActualThemeChanged;
            dialog.Loaded -= Dialog_Loaded;
            dialog.Closed -= Dialog_Closed;
            TrackedDialogs.Remove(dialog);
        }
    }

    private static void UpdateAccentIcons(DependencyObject? element, bool insideButton, XamlRoot root)
    {
        if (element == null || insideButton)
            return;

        if (element is FontIcon icon)
            icon.Foreground = IconMessageDialog.GetAccentButtonBrushForRoot(root);

        if (element is Button)
            return;

        int childCount = VisualTreeHelper.GetChildrenCount(element);
        for (int index = 0; index < childCount; index++)
            UpdateAccentIcons(VisualTreeHelper.GetChild(element, index), insideButton: false, root);
    }

    private static void RefreshButtonContentColors(DependencyObject? element)
    {
        if (element == null)
            return;

        if (element is Button button)
        {
            SetContentForeground(button.Content as DependencyObject, button.Foreground);
            return;
        }

        int childCount = VisualTreeHelper.GetChildrenCount(element);
        for (int index = 0; index < childCount; index++)
            RefreshButtonContentColors(VisualTreeHelper.GetChild(element, index));
    }

    private static void SetContentForeground(DependencyObject? element, Microsoft.UI.Xaml.Media.Brush foreground)
    {
        if (element == null)
            return;

        if (element is TextBlock textBlock)
            textBlock.Foreground = foreground;
        else if (element is FontIcon fontIcon)
            fontIcon.Foreground = foreground;

        int childCount = VisualTreeHelper.GetChildrenCount(element);
        for (int index = 0; index < childCount; index++)
            SetContentForeground(VisualTreeHelper.GetChild(element, index), foreground);
    }
}
