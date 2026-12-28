using WpfClient.Localization;
using System.Windows;
using WpfClient.DTO;

namespace WpfClient.Views.Knjiga;

public partial class UkloniAutoraDialog : Window
{
    public UkloniAutoraDialog(AutorDTO autor, string naslov)
    {
        InitializeComponent();
        Pitanje.Text = L.Get("RemoveAuthorQuestion", autor.Ime, autor.Prezime, naslov);
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
