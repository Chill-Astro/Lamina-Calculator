using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
namespace Lamina.Views
{
    public sealed partial class HFPage : Page
    {
        static string temp = "";
        private ContentDialog? _activeResultDialog;

        public HFPage()
        {
            this.InitializeComponent();
        }

        private async void Calculate_Click(object sender, RoutedEventArgs e)
        {
            double a = SideA.Value;
            double b = SideB.Value;
            double c = SideC.Value;

            if (a < 0 || b < 0 || c < 0)
            {
                temp = "";
                await ShowResultPopup("Negative Sides Entered", false);
                return;
            }

            if (double.IsNaN(a) || double.IsNaN(b) || double.IsNaN(c))
            {
                temp = "";
                await ShowResultPopup("No Input Given", false);
                return;
            }

            if (a == 0 || b == 0 || c == 0)
            {
                temp = "";
                await ShowResultPopup("Invalid Dimensions", false);
                return;
            }

            // Triangle Inequality Check ( Sum of any two sides must be greater than the third )
            if (a + b <= c || a + c <= b || b + c <= a)
            {
                temp = "";
                await ShowResultPopup("Invalid Triangle", false);
                return;
            }

            // MATHING TIME!
            try
            {
                double s = (a + b + c) / 2.0;
                double area = Math.Sqrt(s * (s - a) * (s - b) * (s - c));

                if (double.IsNaN(area) || double.IsInfinity(area)) throw new Exception();

                temp = area.ToString("N2");
                await ShowResultPopup(temp, true);
            }
            catch
            {
                temp = "";
                await ShowResultPopup("Calculation Error", false);
            }
        }

        private async System.Threading.Tasks.Task ShowResultPopup(string actualValue, bool isSuccess)
        {
            var content = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Spacing = 18
            };

            if (isSuccess)
            {
                content.Children.Add(new TextBlock
                {
                    Text = "AREA",
                    FontSize = 20,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                });

                var resultText = new TextBlock
                {
                    Text = actualValue,
                    FontSize = 36,
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    IsTextSelectionEnabled = true
                };
                content.Children.Add(resultText);

                var actions = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Spacing = 8
                };
                Button copyButton = Lamina.Helpers.IconMessageDialog.CreateButton(
                    "Copy", "\uE8C8", "AccentButtonStyle");
                copyButton.Click += CopyButton_Click;
                actions.Children.Add(copyButton);
                actions.Children.Add(CreateCloseButton());
                content.Children.Add(actions);
            }
            else
            {
                content.Children.Add(new FontIcon
                {
                    FontFamily = (Microsoft.UI.Xaml.Media.FontFamily)Application.Current.Resources["SymbolThemeFontFamily"],
                    FontSize = 64,
                    Glyph = "\uEA39",
                    Foreground = Lamina.Helpers.IconMessageDialog.GetAccentButtonBrushForRoot(this.Content.XamlRoot),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                content.Children.Add(new TextBlock
                {
                    Text = actualValue,
                    FontSize = 18,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                });
                content.Children.Add(CreateCloseButton());
            }

            var resultDialog = new ContentDialog
            {
                Content = content,
                XamlRoot = App.MainWindow.Content.XamlRoot
            };
            Lamina.Helpers.IconMessageDialog.ApplyTheme(resultDialog);
            _activeResultDialog = resultDialog;
            try
            {
                await resultDialog.ShowAsync();
            }
            finally
            {
                _activeResultDialog = null;
            }
        }

        private Button CreateCloseButton()
        {
            Button closeButton = Lamina.Helpers.IconMessageDialog.CreateButton(
                "Close", "\uE711", "AccentButtonStyle");
            closeButton.HorizontalAlignment = HorizontalAlignment.Center;
            closeButton.Click += (_, _) => _activeResultDialog?.Hide();
            return closeButton;
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(temp)) return;
            var dataPackage = new DataPackage();
            dataPackage.SetText(temp);
            Clipboard.SetContent(dataPackage);
        }
    }
}
