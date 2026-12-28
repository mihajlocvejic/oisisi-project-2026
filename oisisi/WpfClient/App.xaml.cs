using System.IO;
using System.Windows;

namespace WpfClient
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            Localization.L.SetLanguage("sr");
            base.OnStartup(e);
            try
            {
                new MainWindow().Show();
            }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, "Učitavanje podataka nije uspelo",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
        }
    }

}
