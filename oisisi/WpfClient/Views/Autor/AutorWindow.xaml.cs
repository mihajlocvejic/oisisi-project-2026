using WpfClient.Localization;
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
        Birth.Language = L.DateLanguage;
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
        Addresses.Items.Add(L.Get("NewAddress"));
        foreach (var address in addresses.GetAll())
            Addresses.Items.Add(address);
        Addresses.SelectedIndex = 0;
        if (author != null)
        {
            Title = L.Get("EditAuthor");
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

        var dialog = new UkloniKnjiguAutoraDialog(book.Naziv,
            _books.RemovesChief(book.ISBN, _editingId)) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        try
        {
            if (_books.UkloniAutoraSaKnjige(_editingId, book.ISBN))
                RefreshAuthorBooks();
            else
                LocalizedMessageBox.Show(this, L.Get("LinkMissing"), L.Get("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LocalizedMessageBox.Show(this, L.Get("RemoveFailed"),
                L.Get("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void InputChanged(object sender, TextChangedEventArgs e)
    {
        if (e.OriginalSource is DatePickerTextBox date)
            DateTime.TryParseExact(date.Text, ["d.M.yyyy", "d.M.yyyy.", "d/M/yyyy"], CultureInfo.InvariantCulture,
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
        if (error.Length == 0 && _editingId != null && int.TryParse(form.Iskustvo, out int years)
            && years < 5 && _authors.IsPublisherChief(_editingId))
            error = L.Get("ChiefExperience");
        if (_editingId == null && form.BrojLicneKarte.Length > 0 && _authors.GetById(form.BrojLicneKarte) != null)
            error = L.Get("DuplicateAuthor");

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
            bool saved = _editingId == null
                ? _authors.AddWithAddress(form.ToAutor(), _addresses, out _)
                : _authors.UpdateWithAddress(_editingId, form.ToAutor(), _addresses, out _);
            if (saved)
                DialogResult = true;
            else
                Feedback.Text = L.Get("AuthorSaveFailed");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = L.Get("SaveRetry");
        }
    }
}
