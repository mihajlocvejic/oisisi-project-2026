using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Core.Controllers;
using Core.Utils;
using WpfClient.DTO;
using AutorModel = Core.Models.Autor;
using IzdavacModel = Core.Models.Izdavac;
using KnjigaModel = Core.Models.Knjiga;

namespace WpfClient.Views.Knjiga;

public partial class KnjigaWindow : Window
{
    private readonly KnjigaController _knjigaController;
    private readonly IzdavacController _izdavacController;
    private readonly KnjigaModel? _postojeca;

    public KnjigaWindow(KnjigaController knjigaController,
        IzdavacController izdavacController, KnjigaModel? postojeca = null)
    {
        InitializeComponent();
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
            Title = Heading.Text = "Izmena knjige";
            ISBNTextBox.Text = _postojeca.ISBN;
            ISBNTextBox.IsReadOnly = true;
            NazivTextBox.Text = _postojeca.Naziv;
            ZanrTextBox.Text = _postojeca.Zanr;
            GodinaTextBox.Text = _postojeca.GodinaIzdanja.ToString();
            CenaTextBox.Text = _postojeca.Cena.ToString(CultureInfo.CurrentCulture);
            BrojStranaTextBox.Text = _postojeca.BrojStrana.ToString();
            IzdavacComboBox.SelectedItem = izdavaci.FirstOrDefault(i =>
                EntityComparison.SameIdentifier(i.Sifra, _postojeca.SifraIzdavaca));
            AutoriLabel.Text = "Autori";
            AutoriListBox.ItemsSource = _knjigaController.GetAutoriKnjige(_postojeca.ISBN);
            AutoriListBox.IsEnabled = false;
        }

        AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => ValidateForm()), true);
        IzdavacComboBox.SelectionChanged += (_, _) => ValidateForm();
        AutoriListBox.SelectionChanged += (_, _) => ValidateForm();
        ValidateForm();
    }

    private KnjigaFormDTO? ValidateForm()
    {
        var form = new KnjigaFormDTO(ISBNTextBox.Text.Trim(), NazivTextBox.Text.Trim(),
            ZanrTextBox.Text.Trim(), GodinaTextBox.Text.Trim(), CenaTextBox.Text.Trim(),
            BrojStranaTextBox.Text.Trim(), (IzdavacComboBox.SelectedItem as IzdavacModel)?.Sifra);

        string error = form.Validate();
        if (error.Length == 0 && _postojeca == null && _knjigaController.GetByISBN(form.ISBN) != null)
            error = "Knjiga sa tim ISBN brojem već postoji.";
        if (error.Length == 0 && _izdavacController.GetById(form.SifraIzdavaca!) == null)
            error = "Izabrani izdavač ne postoji.";
        if (error.Length == 0 && _postojeca == null && AutoriListBox.SelectedItems
            .Cast<AutorModel>().Any(a => !_knjigaController.AutorPostoji(a.BrojLicneKarte)))
            error = "Izabrani autor ne postoji.";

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
            bool saved = _postojeca == null
                ? _knjigaController.Add(knjiga, AutoriListBox.SelectedItems
                    .Cast<AutorModel>().Select(a => a.BrojLicneKarte).ToList())
                : _knjigaController.Update(_postojeca.ISBN, knjiga);

            if (saved)
                DialogResult = true;
            else
                Feedback.Text = "Knjiga nije sačuvana. Proverite ISBN i ostale podatke.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = "Čuvanje nije uspelo. Proverite pristup CSV datotekama i pokušajte ponovo.";
        }
    }
}