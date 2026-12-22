using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace Lamina.Views
{
    public sealed partial class HFPage : Page
    {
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
                await Lamina.Helpers.ScriptieResultDialog.ShowAsync(
                    this.Content.XamlRoot, "Error", "Negative Sides Entered", false);
                return;
            }

            if (double.IsNaN(a) || double.IsNaN(b) || double.IsNaN(c))
            {
                await Lamina.Helpers.ScriptieResultDialog.ShowAsync(
                    this.Content.XamlRoot, "Error", "No Input Given", false);
                return;
            }

            if (a == 0 || b == 0 || c == 0)
            {
                await Lamina.Helpers.ScriptieResultDialog.ShowAsync(
                    this.Content.XamlRoot, "Error", "Invalid Dimensions", false);
                return;
            }

            // Triangle Inequality Check ( Sum of any two sides must be greater than the third )
            if (a + b <= c || a + c <= b || b + c <= a)
            {
                await Lamina.Helpers.ScriptieResultDialog.ShowAsync(
                    this.Content.XamlRoot, "Error", "Invalid Triangle", false);
                return;
            }

            // MATHING TIME!
            try
            {
                double s = (a + b + c) / 2.0;
                double area = Math.Sqrt(s * (s - a) * (s - b) * (s - c));

                if (double.IsNaN(area) || double.IsInfinity(area)) throw new Exception();

                await Lamina.Helpers.ScriptieResultDialog.ShowAsync(
                    this.Content.XamlRoot, "Area", area.ToString("N2"), true);
            }
            catch
            {
                await Lamina.Helpers.ScriptieResultDialog.ShowAsync(
                    this.Content.XamlRoot, "Error", "Calculation Error", false);
            }
        }
    }
}
