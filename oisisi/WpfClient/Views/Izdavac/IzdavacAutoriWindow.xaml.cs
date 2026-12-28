using WpfClient.Localization;
using System.Windows;
using System.Windows.Controls;
using WpfClient.DTO;

namespace WpfClient.Views.Izdavac;

public partial class IzdavacAutoriWindow : Window
{
    public IzdavacAutoriWindow(IzdavacDTO izdavac, List<AutorDTO> autori)
    {
        InitializeComponent();
        IzdavacText.Text = L.Get("PublisherLabel", izdavac.Naziv, izdavac.Sifra);
        AutoriGrid.ItemsSource = autori;
        SearchText.IsEnabled = autori.Count > 0;
        BrojAutora.Text = autori.Count == 0 ? L.Get("NoPublisherAuthorsLinked") : L.Get("AuthorCountValue", autori.Count);
    }

    private void SearchText_Changed(object sender, TextChangedEventArgs e)
    {
        string query = SearchText.Text.Trim();
        bool Contains(string value) => value.Contains(query, StringComparison.CurrentCultureIgnoreCase);
        AutoriGrid.Items.Filter = query.Length == 0 ? null : item => item is AutorDTO a &&
            (Contains($"{a.Ime} {a.Prezime}") || Contains(a.DatumRodjenja.ToString("dd.MM.yyyy")) ||
             Contains(a.Adresa) || Contains(a.Telefon) || Contains(a.Email));
        BrojAutora.Text = AutoriGrid.Items.Count == 0
            ? L.Get("NoSearchResults")
            : L.Get("AuthorCountValue", AutoriGrid.Items.Count);
    }
}
