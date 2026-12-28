using System.Windows;

namespace WpfClient.Views.Posetilac;

public partial class PonistiKupovinuDialog : Window
{
    public PonistiKupovinuDialog(string naziv)
    {
        InitializeComponent();
        Pitanje.Text = $"Da li zelite da ponistite kupovinu knjige \"{naziv}\"?";
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
