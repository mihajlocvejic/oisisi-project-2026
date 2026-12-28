using WpfClient.Localization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using KnjigaModel = Core.Models.Knjiga;

namespace WpfClient.Views.Posetilac;

public partial class DodajZeljuDialog : Window
{
    private readonly PosetilacController _controller;
    private readonly string _brojClanskeKarte;

    public DodajZeljuDialog(PosetilacController controller, string brojClanskeKarte)
    {
        InitializeComponent();
        _controller = controller;
        _brojClanskeKarte = brojClanskeKarte;
        RefreshBooks();
    }

    private void RefreshBooks()
    {
        var knjige = _controller.GetDostupneKnjigeZaZelju(_brojClanskeKarte);
        KnjigeList.ItemsSource = knjige;
        Feedback.Text = knjige.Count == 0 ? L.Get("NoWishlistBooks") : string.Empty;
        DodajButton.IsEnabled = KnjigeList.SelectedItem is KnjigaModel;
    }

    private void KnjigeList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        DodajButton.IsEnabled = KnjigeList.SelectedItem is KnjigaModel;
    }

    private void Dodaj_Click(object sender, RoutedEventArgs e)
    {
        if (KnjigeList.SelectedItem is not KnjigaModel knjiga)
            return;

        try
        {
            if (_controller.AddZelja(_brojClanskeKarte, knjiga.ISBN))
                DialogResult = true;
            else
            {
                RefreshBooks();
                Feedback.Text = L.Get("WishUnavailable");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = L.Get("SaveCsvFailed");
        }
    }
}
