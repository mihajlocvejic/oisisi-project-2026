using WpfClient.Localization;
using System.Windows;
using System.Windows.Controls;
using WpfClient.DTO;

namespace WpfClient.Views.Knjiga;

public partial class OdaberiAutoraDialog : Window
{
    public AutorDTO? IzabraniAutor => Autori.SelectedItem as AutorDTO;

    public OdaberiAutoraDialog(List<AutorDTO> autori)
    {
        InitializeComponent();
        Autori.ItemsSource = autori;
        if (autori.Count == 0)
            Opis.Text = L.Get("NoRegisteredAuthors");
    }

    private void Autori_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        Confirm.IsEnabled = IzabraniAutor != null;

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
