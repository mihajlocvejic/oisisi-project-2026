using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Core.Controllers;
using Core.Models;
using Core.Observer;
using WpfClient.DTO;
using PosetilacModel = Core.Models.Posetilac;

namespace WpfClient.Views.Posetilac;

public partial class PosetilacDialog : Window, IObserver
{
    private readonly PosetilacController _posetilacController;
    private readonly AdresaController _adresaController;
    private readonly KnjigaController _knjigaController;
    private readonly string? _editingId;
    private DateTime? _datumRodjenja;

    public PosetilacDialog(PosetilacController posetilacController,
        AdresaController adresaController, KnjigaController knjigaController,
        PosetilacModel? postojeci = null)
    {
        InitializeComponent();
        _posetilacController = posetilacController;
        _adresaController = adresaController;
        _knjigaController = knjigaController;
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
            Title = "Izmena posetioca";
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
            InitializeEditTabs();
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

    private void InitializeEditTabs()
    {
        // Ista forma se koristi za dodavanje i za tab Informacije pri izmeni.
        AddFormHost.Content = null;
        AddFormHost.Visibility = Visibility.Collapsed;
        InformationForm.MaxWidth = 440;
        InformationTab.Content = InformationForm;
        EditTabs.Visibility = Visibility.Visible;
        EditTabs.SelectedItem = InformationTab;
        Width = 900;
        MinWidth = 700;
        _posetilacController.Subscribe(this);
        Closed += (_, _) => _posetilacController.Unsubscribe(this);
        Update();
    }

    public void Update()
    {
        if (_editingId == null || _posetilacController.GetById(_editingId) is not { } posetilac)
            return;

        RefreshBookLists(posetilac);
    }

    private void RefreshBookLists(PosetilacModel posetilac)
    {
        var kupovine = posetilac.Kupovine.Select(kupovina =>
            new KupljenaKnjigaDTO(kupovina, _knjigaController.GetByISBN(kupovina.ISBN))).ToList();
        var zelje = posetilac.ListaZeljaISBN.Select(isbn =>
            new ZeljenaKnjigaDTO(isbn, _knjigaController.GetByISBN(isbn))).ToList();

        KupovineGrid.ItemsSource = kupovine;
        ZeljeGrid.ItemsSource = zelje;
        KupovineCount.Text = kupovine.Count == 0 ? "Posetilac nema kupovina." : $"Broj kupovina: {kupovine.Count}";
        ZeljeCount.Text = zelje.Count == 0 ? "Lista zelja je prazna." : $"Broj knjiga na listi zelja: {zelje.Count}";
        ProsecnaOcenaText.Text = $"Prosecna ocena: {posetilac.ProsecnaOcena:F2}";
        decimal ukupnaPotrosnja = posetilac.Kupovine.Sum(k => _knjigaController.GetByISBN(k.ISBN)?.Cena ?? 0m);
        UkupnaPotrosnjaText.Text = $"Ukupna potrosnja: {ukupnaPotrosnja:N2}";
        PonistiKupovinuButton.IsEnabled = KupovineGrid.SelectedItem is KupljenaKnjigaDTO;
    }

    private void KupovineGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        PonistiKupovinuButton.IsEnabled = KupovineGrid.SelectedItem is KupljenaKnjigaDTO;
    }

    private void PonistiKupovinu_Click(object sender, RoutedEventArgs e)
    {
        if (_editingId == null || KupovineGrid.SelectedItem is not KupljenaKnjigaDTO kupovina)
            return;

        var dialog = new PonistiKupovinuDialog(kupovina.Naziv) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            if (!_posetilacController.PonistiKupovinu(_editingId, kupovina.Id))
                MessageBox.Show(this, "Kupovina nije pronadena.", "Greska", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Ponistavanje kupovine nije uspelo. Proverite pristup CSV datotekama.",
                "Greska", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DodajZelju_Click(object sender, RoutedEventArgs e)
    {
        if (_editingId == null)
            return;

        var dialog = new DodajZeljuDialog(_posetilacController, _editingId) { Owner = this };
        dialog.ShowDialog();
    }

    private void Kupovina_Click(object sender, RoutedEventArgs e)
    {
        if (_editingId == null || ZeljeGrid.SelectedItem is not ZeljenaKnjigaDTO knjiga)
            return;

        var dialog = new KupovinaDialog(_posetilacController, _editingId, knjiga) { Owner = this };
        dialog.ShowDialog();
    }

    private void RemoveWish_Click(object sender, RoutedEventArgs e)
    {
        if (_editingId == null || ZeljeGrid.SelectedItem is not ZeljenaKnjigaDTO knjiga)
            return;

        const string title = "Uklanjanje knjige sa liste želja";
        if (MessageBox.Show(this, $"Ukloniti knjigu „{knjiga.Naziv}“ (ISBN {knjiga.ISBN}) sa liste želja?",
                title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        try
        {
            if (!_posetilacController.RemoveZelja(_editingId, knjiga.ISBN))
            {
                Update();
                MessageBox.Show(this, "Knjigu nije moguće ukloniti sa liste želja.", title,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Čuvanje nije uspelo. Proverite pristup CSV datotekama i pokušajte ponovo.",
                title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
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
