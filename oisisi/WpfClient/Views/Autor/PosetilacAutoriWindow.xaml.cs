using WpfClient.Localization;
using System.Windows;
using System.Windows.Controls;
using WpfClient.DTO;

namespace WpfClient.Views.Autor;

public partial class PosetilacAutoriWindow : Window
{
    public PosetilacAutoriWindow(PosetilacDTO visitor, List<AutorDTO> authors)
    {
        InitializeComponent();
        PosetilacText.Text = L.Get("VisitorLabel", visitor.Ime, visitor.Prezime, visitor.BrojClanskeKarte);
        ResultsGrid.ItemsSource = authors;
        SearchText.IsEnabled = authors.Count > 0;
        ResultCount.Text = authors.Count == 0
            ? L.Get("NoWishlistAuthors")
            : L.Get("AuthorCountValue", authors.Count);
    }

    private void SearchText_Changed(object sender, TextChangedEventArgs e)
    {
        var query = SearchText.Text.Trim();
        ResultsGrid.Items.Filter = query.Length == 0 ? null : item => item is AutorDTO a &&
            ($"{a.Ime} {a.Prezime}".Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
             a.Email.Contains(query, StringComparison.OrdinalIgnoreCase));
        ResultCount.Text = ResultsGrid.Items.Count == 0
            ? L.Get("NoSearchResults")
            : L.Get("AuthorCountValue", ResultsGrid.Items.Count);
    }
}
