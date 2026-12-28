using WpfClient.Localization;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Core.Controllers;
using Core.Observer;
using Core.Utils;
using WpfClient.DTO;
using AutorModel = Core.Models.Autor;
using IzdavacModel = Core.Models.Izdavac;
using KnjigaModel = Core.Models.Knjiga;

namespace WpfClient.Views.Knjiga;

public partial class KnjigaWindow : Window, IObserver
{
    private readonly KnjigaController _knjigaController;
    private readonly IzdavacController _izdavacController;
    private readonly KnjigaModel? _postojeca;

    public KnjigaWindow(KnjigaController knjigaController,
        IzdavacController izdavacController, KnjigaModel? postojeca = null)
    {
        InitializeComponent();
        Language = L.DateLanguage;
        _knjigaController = knjigaController;
        _izdavacController = izdavacController;
        _postojeca = postojeca;

        var izdavaci = _izdavacController.GetAll();
        IzdavacComboBox.ItemsSource = izdavaci;

        if (_postojeca == null)
        {
            AutoriListBox.ItemsSource = _izdavacController.GetAllAutori();
        }
        else
        {
            Title = L.Get("EditBook");
            ISBNTextBox.Text = _postojeca.ISBN;
            ISBNTextBox.IsReadOnly = true;
            NazivTextBox.Text = _postojeca.Naziv;
            ZanrTextBox.Text = _postojeca.Zanr;
            GodinaTextBox.Text = _postojeca.GodinaIzdanja.ToString();
            CenaTextBox.Text = _postojeca.Cena.ToString(L.DisplayCulture);
            BrojStranaTextBox.Text = _postojeca.BrojStrana.ToString();
            IzdavacComboBox.SelectedItem = izdavaci.FirstOrDefault(i =>
                EntityComparison.SameIdentifier(i.Sifra, _postojeca.SifraIzdavaca));
            AutoriListBox.Visibility = Visibility.Collapsed;
            AutorPanel.Visibility = Visibility.Visible;
            _knjigaController.Subscribe(this);
            Closed += (_, _) => _knjigaController.Unsubscribe(this);
            Update();
        }

        AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => ValidateForm()), true);
        IzdavacComboBox.SelectionChanged += (_, _) => ValidateForm();
        AutoriListBox.SelectionChanged += (_, _) => ValidateForm();
        ValidateForm();
    }

    public void Update()
    {
        if (_postojeca == null)
            return;

        var autori = _knjigaController.GetAutoriKnjige(_postojeca.ISBN)
            .Select(a => new AutorDTO(a)).ToList();
        AutoriLabel.Text = autori.Count > 1 ? L.Get("AuthorsCountLabel", autori.Count) : L.Get("AuthorRequired");
        PovezaniAutori.ItemsSource = autori;
        PovezaniAutori.SelectedIndex = autori.Count == 0 ? -1 : 0;
        PovezaniAutori.IsEnabled = autori.Count > 1;
        DodajAutora.IsEnabled = autori.Count == 0;
        UkloniAutora.IsEnabled = autori.Count > 0;
    }

    private void DodajAutora_Click(object sender, RoutedEventArgs e)
    {
        if (_postojeca == null || !DodajAutora.IsEnabled)
            return;

        var dialog = new OdaberiAutoraDialog(_izdavacController.GetAllAutori()
            .Select(a => new AutorDTO(a)).ToList()) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.IzabraniAutor is not AutorDTO autor)
            return;

        SacuvajVezu(() => _knjigaController.DodajAutoraNaKnjigu(autor.BrojLicneKarte, _postojeca.ISBN));
    }

    private void UkloniAutora_Click(object sender, RoutedEventArgs e)
    {
        if (_postojeca == null || PovezaniAutori.SelectedItem is not AutorDTO autor)
            return;

        var dialog = new UkloniAutoraDialog(autor, _postojeca.Naziv,
            _knjigaController.RemovesChief(_postojeca.ISBN, autor.BrojLicneKarte)) { Owner = this };
        if (dialog.ShowDialog() == true)
            SacuvajVezu(() => _knjigaController.UkloniAutoraSaKnjige(autor.BrojLicneKarte, _postojeca.ISBN));
    }

    private void SacuvajVezu(Func<bool> sacuvaj)
    {
        try
        {
            if (!sacuvaj())
                Feedback.Text = L.Get("AuthorLinkNotChanged");
            else
                ValidateForm();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = L.Get("AuthorLinkFailed");
        }
    }

    private KnjigaFormDTO? ValidateForm()
    {
        var form = new KnjigaFormDTO(ISBNTextBox.Text.Trim(), NazivTextBox.Text.Trim(),
            ZanrTextBox.Text.Trim(), GodinaTextBox.Text.Trim(), CenaTextBox.Text.Trim(),
            BrojStranaTextBox.Text.Trim(), (IzdavacComboBox.SelectedItem as IzdavacModel)?.Sifra);

        string error = form.Validate();
        if (error.Length == 0 && _postojeca == null && _knjigaController.GetByISBN(form.ISBN) != null)
            error = L.Get("DuplicateBook");
        if (error.Length == 0 && _izdavacController.GetById(form.SifraIzdavaca!) == null)
            error = L.Get("PublisherMissing");
        if (error.Length == 0 && _postojeca == null && AutoriListBox.SelectedItems
            .Cast<AutorModel>().Any(a => !_knjigaController.AutorPostoji(a.BrojLicneKarte)))
            error = L.Get("AuthorMissing");

        Feedback.Text = error;
        Confirm.IsEnabled = error.Length == 0;
        return Confirm.IsEnabled ? form : null;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var form = ValidateForm();
        if (form == null)
            return;

        try
        {
            var knjiga = form.ToKnjiga(_postojeca);
            if (_postojeca != null && _knjigaController.RemovesChief(_postojeca.ISBN, newPublisher: knjiga.SifraIzdavaca)
                && LocalizedMessageBox.Show(this, L.Get("ChiefRemovalWarning"), Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;
            bool saved = _postojeca == null
                ? _knjigaController.Add(knjiga, AutoriListBox.SelectedItems
                    .Cast<AutorModel>().Select(a => a.BrojLicneKarte).ToList())
                : _knjigaController.Update(_postojeca.ISBN, knjiga);

            if (saved)
                DialogResult = true;
            else
                Feedback.Text = L.Get("BookSaveFailed");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = L.Get("SaveRetry");
        }
    }
}
