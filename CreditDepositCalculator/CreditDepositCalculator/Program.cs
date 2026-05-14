using System;
using System.Windows.Forms;

namespace CreditDepositCalculator
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // Start the WPF application and show MainWindow directly.
            // This project contains WPF `App.xaml` and `MainWindow.xaml`.
            try
            {
                if (System.Windows.Application.Current == null)
                {
                    var app = new App();
                    app.InitializeComponent();
                    var main = new MainWindow();
                    app.Run(main);
                }
                else
                {
                    // If WPF Application already exists, just show the window.
                    var main = new MainWindow();
                    System.Windows.Application.Current.Run(main);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(ex.ToString(), "Startup error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }
}
