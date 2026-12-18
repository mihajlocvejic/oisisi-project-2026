using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Core.Controllers;
using Core.Models;
using WpfClient.DTO;
using PosetilacModel = Core.Models.Posetilac;

namespace WpfClient.Views.Posetilac;

public partial class PosetilacDialog : Window
{
    private readonly PosetilacController _posetilacController;
    private readonly AdresaController _adresaController;
    private readonly string? _editingId;
    private DateTime? _datumRodjenja;

    public PosetilacDialog(PosetilacController posetilacController,
        AdresaController adresaController, PosetilacModel? postojeci = null)
    {
        InitializeComponent();
        _posetilacController = posetilacController;
        _adresaController = adresaController;
        _editingId = postojeci?.BrojClanskeKarte;

        AdresaComboBox.Items.Add("Unesi novu adresu");
        foreach (var adresa in _adresaController.GetAll())
            AdresaComboBox.Items.Add(adresa);
        AdresaComboBox.SelectedIndex = 0;
        StatusComboBox.ItemsSource = Enum.GetValues<StatusPosetioca>();
        StatusComboBox.SelectedItem = StatusPosetioca.R;
        DatumRodjenjaPicker.DisplayDateEnd = DateTime.Today;

        if (postojeci != null)
        {
            Title = Heading.Text = "Izmena posetioca";
            BrojClanskeKarteTextBox.Text = postojeci.BrojClanskeKarte;
            BrojClanskeKarteTextBox.IsReadOnly = true;
            ImeTextBox.Text = postojeci.Ime;
            PrezimeTextBox.Text = postojeci.Prezime;
            DatumRodjenjaPicker.SelectedDate = postojeci.DatumRodjenja;
            TelefonTextBox.Text = postojeci.KontaktTelefon;
            EmailTextBox.Text = postojeci.Email;
            GodinaClanstvaTextBox.Text = postojeci.GodinaClanstva.ToString();
            StatusComboBox.SelectedItem = postojeci.Status;
            AdresaComboBox.SelectedItem = postojeci.Adresa;
        }

        _datumRodjenja = DatumRodjenjaPicker.SelectedDate;
        DatumRodjenjaPicker.SelectedDateChanged += (_, _) =>
        {
            _datumRodjenja = DatumRodjenjaPicker.SelectedDate;
            ValidateForm();
        };
        DatumRodjenjaPicker.DateValidationError += (_, e) =>
        {
            e.ThrowException = false;
            _datumRodjenja = null;
            ValidateForm();
        };
        AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(InputChanged), true);
        StatusComboBox.SelectionChanged += (_, _) => ValidateForm();
        AdresaComboBox.SelectionChanged += (_, _) => AddressChanged();
        AddressChanged();
    }

    private void InputChanged(object sender, TextChangedEventArgs e)
    {
        if (e.OriginalSource is DatePickerTextBox date)
        {
            _datumRodjenja = DateTime.TryParseExact(date.Text.Trim(),
                ["d.M.yyyy", "d.M.yyyy."], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime datum) ? datum : null;
        }
        ValidateForm();
    }

    private void AddressChanged()
    {
        AddressFields.Visibility = AdresaComboBox.SelectedItem is Adresa
            ? Visibility.Collapsed : Visibility.Visible;
        ValidateForm();
    }

    private PosetilacFormDTO? ValidateForm()
    {
        var adresa = AdresaComboBox.SelectedItem as Adresa ?? new Adresa(
            UlicaTextBox.Text.Trim(), BrojTextBox.Text.Trim(),
            GradTextBox.Text.Trim(), DrzavaTextBox.Text.Trim());
        var form = new PosetilacFormDTO(ImeTextBox.Text.Trim(), PrezimeTextBox.Text.Trim(),
            BrojClanskeKarteTextBox.Text.Trim(), _datumRodjenja, TelefonTextBox.Text.Trim(),
            EmailTextBox.Text.Trim(), GodinaClanstvaTextBox.Text.Trim(),
            StatusComboBox.SelectedItem as StatusPosetioca?, adresa);

        string error = form.Validate();
        if (error.Length == 0 && _editingId == null &&
            _posetilacController.GetById(form.BrojClanskeKarte) != null)
            error = "Posetilac sa tim brojem članske karte već postoji.";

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
            string error;
            bool saved = _editingId == null
                ? _posetilacController.AddWithAddress(form.ToPosetilac(), _adresaController, out error)
                : _posetilacController.UpdateWithAddress(_editingId, form.ToPosetilac(), _adresaController, out error);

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