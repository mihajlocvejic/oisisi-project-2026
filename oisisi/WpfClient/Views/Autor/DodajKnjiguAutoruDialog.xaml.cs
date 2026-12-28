using System.IO;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using KnjigaModel = Core.Models.Knjiga;

namespace WpfClient.Views.Autor;

public partial class DodajKnjiguAutoruDialog : Window
{
    private readonly KnjigaController _books;
    private readonly string _authorId;

    public DodajKnjiguAutoruDialog(KnjigaController books, string authorId)
    {
        InitializeComponent();
        _books = books;
        _authorId = authorId;
        RefreshBooks();
    }

    private void RefreshBooks()
    {
        var books = _books.GetDostupneKnjigeAutoru(_authorId);
        BooksList.ItemsSource = books;
        Feedback.Text = books.Count == 0 ? "Nema knjiga za dodavanje." : string.Empty;
        Confirm.IsEnabled = BooksList.SelectedItem is KnjigaModel;
    }

    private void BooksList_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        Confirm.IsEnabled = BooksList.SelectedItem is KnjigaModel;

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (BooksList.SelectedItem is not KnjigaModel book) return;
        try
        {
            if (_books.DodajAutoraNaKnjigu(_authorId, book.ISBN))
                DialogResult = true;
            else
            {
                RefreshBooks();
                Feedback.Text = "Knjiga nije dostupna za dodavanje.";
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = "Cuvanje nije uspelo. Proverite pristup CSV datotekama.";
        }
    }
}
