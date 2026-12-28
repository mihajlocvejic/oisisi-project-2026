using WpfClient.Localization;
using System.Windows;

namespace WpfClient.Views.Posetilac;

public partial class PonistiKupovinuDialog : Window
{
    public PonistiKupovinuDialog(string naziv)
    {
        InitializeComponent();
        Pitanje.Text = L.Get("CancelPurchaseQuestion", naziv);
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
