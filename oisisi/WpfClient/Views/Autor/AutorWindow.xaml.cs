using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Core.Controllers;
using Core.Models;
using WpfClient.DTO;

namespace WpfClient.Views.Autor;

public partial class AutorWindow : Window
{
    private readonly AutorController _authors;
    private readonly AdresaController _addresses;
    private readonly KnjigaController _books;
    private DateTime _birthDate;

    private readonly string? _editingId;

    public AutorWindow(AutorController authors, AdresaController addresses, KnjigaController books,
        Core.Models.Autor? author = null)
    {
        InitializeComponent();
        _authors = authors;
        _addresses = addresses;
        _books = books;
        _editingId = author?.BrojLicneKarte;
        Birth.DisplayDateEnd = DateTime.Today;
        Birth.SelectedDateChanged += (_, _) =>
        {
            _birthDate = Birth.SelectedDate ?? default;
            ValidateForm();
        };
        AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(InputChanged), true);
        Addresses.Items.Add("Unesi novu adresu");
        foreach (var address in addresses.GetAll())
            Addresses.Items.Add(address);
        Addresses.SelectedIndex = 0;
        if (author != null)
        {
            Title = "Izmena autora";
            Card.IsReadOnly = true;
            Card.Text = author.BrojLicneKarte;
            FirstName.Text = author.Ime;
            LastName.Text = author.Prezime;
            Birth.SelectedDate = author.DatumRodjenja;
            Phone.Text = author.Telefon;
            Email.Text = author.Email;
            Experience.Text = author.GodineIskustva.ToString();
            Addresses.SelectedItem = author.Adresa;
            InitializeEditTabs();
            ValidateForm();
        }
    }

    private void InitializeEditTabs()
    {
        AddFormHost.Content = null;
        AddFormHost.Visibility = Visibility.Collapsed;
        InformationForm.MaxWidth = 440;
        InformationTab.Content = InformationForm;
        EditTabs.Visibility = Visibility.Visible;
        EditTabs.SelectedItem = InformationTab;
        Width = 760;
        RefreshAuthorBooks();
    }

    private void RefreshAuthorBooks()
    {
        if (_editingId != null)
            AuthorBooksGrid.ItemsSource = _books.GetKnjigeAutora(_editingId).Select(k => new KnjigaDTO(k)).ToList();
    }

    private void AddBook_Click(object sender, RoutedEventArgs e)
    {
        if (_editingId == null) return;
        var dialog = new DodajKnjiguAutoruDialog(_books, _editingId) { Owner = this };
        if (dialog.ShowDialog() == true)
            RefreshAuthorBooks();
    }

    private void AuthorBooksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        RemoveBookButton.IsEnabled = AuthorBooksGrid.SelectedItem is KnjigaDTO;

    private void RemoveBook_Click(object sender, RoutedEventArgs e)
    {
        if (_editingId == null || AuthorBooksGrid.SelectedItem is not KnjigaDTO book) return;

        var dialog = new UkloniKnjiguAutoraDialog(book.Naziv) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        try
        {
            if (_books.UkloniAutoraSaKnjige(_editingId, book.ISBN))
                RefreshAuthorBooks();
            else
                MessageBox.Show(this, "Veza autora i knjige ne postoji.", "Greska", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Uklanjanje nije uspelo. Proverite pristup CSV datotekama.",
                "Greska", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void InputChanged(object sender, TextChangedEventArgs e)
    {
        if (e.OriginalSource is DatePickerTextBox date)
            DateTime.TryParseExact(date.Text, ["d.M.yyyy", "d.M.yyyy."], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _birthDate);
        ValidateForm();
    }

    private void AddressChanged(object sender, SelectionChangedEventArgs e)
    {
        AddressFields.Visibility = Addresses.SelectedItem is Adresa
            ? Visibility.Collapsed : Visibility.Visible;
        ValidateForm();
    }

    private AutorFormDTO? ValidateForm()
    {
        var address = Addresses.SelectedItem as Adresa ?? new Adresa(
            Street.Text.Trim(), Number.Text.Trim(), City.Text.Trim(), Country.Text.Trim());
        var form = new AutorFormDTO(FirstName.Text.Trim(), LastName.Text.Trim(), Card.Text.Trim(),
            _birthDate, Phone.Text.Trim(), Email.Text.Trim(), Experience.Text.Trim(), address);
        string error = form.Validate();
        if (_editingId == null && form.BrojLicneKarte.Length > 0 && _authors.GetById(form.BrojLicneKarte) != null)
            error = "Autor sa tim brojem lične karte već postoji.";

        Feedback.Text = error;
        Confirm.IsEnabled = error.Length == 0;
        return Confirm.IsEnabled ? form : null;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        var form = ValidateForm();
        if (form == null) return;
        try
        {
            string error;
            bool saved = _editingId == null
                ? _authors.AddWithAddress(form.ToAutor(), _addresses, out error)
                : _authors.UpdateWithAddress(_editingId, form.ToAutor(), _addresses, out error);
            if (saved)
                DialogResult = true;
            else
                Feedback.Text = error;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = "Čuvanje nije uspelo. Proverite pristup CSV datotekama i pokušajte ponovo.";
        }
    }
}
