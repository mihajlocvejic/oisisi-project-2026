using WpfClient.Localization;
using System.Windows;

namespace WpfClient.Views.Autor;

public partial class UkloniKnjiguAutoraDialog : Window
{
    public UkloniKnjiguAutoraDialog(string naziv, bool removesChief)
    {
        InitializeComponent();
        Pitanje.Text = L.Get("RemoveAuthorBookQuestion", naziv);
        if (removesChief) Pitanje.Text += "\n\n" + L.Get("ChiefRemovalWarning");
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
