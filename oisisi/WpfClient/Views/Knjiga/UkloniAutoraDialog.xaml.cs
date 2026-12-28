using WpfClient.Localization;
using System.Windows;
using WpfClient.DTO;

namespace WpfClient.Views.Knjiga;

public partial class UkloniAutoraDialog : Window
{
    public UkloniAutoraDialog(AutorDTO autor, string naslov, bool removesChief)
    {
        InitializeComponent();
        Pitanje.Text = L.Get("RemoveAuthorQuestion", autor.Ime, autor.Prezime, naslov);
        if (removesChief) Pitanje.Text += "\n\n" + L.Get("ChiefRemovalWarning");
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
