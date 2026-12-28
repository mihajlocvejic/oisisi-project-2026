using WpfClient.Localization;
using System.Windows;

namespace WpfClient.Views.Autor;

public partial class UkloniKnjiguAutoraDialog : Window
{
    public UkloniKnjiguAutoraDialog(string naziv)
    {
        InitializeComponent();
        Pitanje.Text = L.Get("RemoveAuthorBookQuestion", naziv);
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
