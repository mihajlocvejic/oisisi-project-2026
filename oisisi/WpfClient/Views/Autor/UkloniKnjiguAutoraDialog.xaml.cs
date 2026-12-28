using System.Windows;

namespace WpfClient.Views.Autor;

public partial class UkloniKnjiguAutoraDialog : Window
{
    public UkloniKnjiguAutoraDialog(string naziv)
    {
        InitializeComponent();
        Pitanje.Text = $"Da li zelite da uklonite knjigu \"{naziv}\" iz liste knjiga autora?";
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
