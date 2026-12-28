using System.IO;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using AutorModel = Core.Models.Autor;

namespace WpfClient.Views.Izdavac;

public partial class PostaviSefaDialog : Window
{
    private readonly IzdavacController _controller;
    private readonly string _sifra;

    public PostaviSefaDialog(IzdavacController controller, string sifra, string naziv)
    {
        InitializeComponent();
        _controller = controller;
        _sifra = sifra;
        IzdavacText.Text = naziv;
        var kandidati = _controller.GetKandidatiZaSefa(sifra);
        KandidatiGrid.ItemsSource = kandidati;
        Feedback.Text = kandidati.Count == 0 ? "Izdavac nema autora izdatih knjiga." : string.Empty;
    }

    private void KandidatiGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        Confirm.IsEnabled = KandidatiGrid.SelectedItem is AutorModel;

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (KandidatiGrid.SelectedItem is not AutorModel autor) return;
        try
        {
            if (_controller.PostaviSefa(_sifra, autor.BrojLicneKarte, out string error))
                DialogResult = true;
            else
                MessageBox.Show(this, error, "Greska", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Cuvanje nije uspelo. Proverite pristup CSV datotekama.",
                "Greska", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
