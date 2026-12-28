using WpfClient.Localization;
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
        Language = L.DateLanguage;
        DatumRodjenjaPicker.Language = L.DateLanguage;
        _posetilacController = posetilacController;
        _adresaController = adresaController;
        _knjigaController = knjigaController;
        _editingId = postojeci?.BrojClanskeKarte;

        AdresaComboBox.Items.Add(L.Get("NewAddress"));
        foreach (var adresa in _adresaController.GetAll())
            AdresaComboBox.Items.Add(adresa);
        AdresaComboBox.SelectedIndex = 0;
        StatusComboBox.ItemsSource = Enum.GetValues<StatusPosetioca>();
        StatusComboBox.SelectedItem = StatusPosetioca.R;
        DatumRodjenjaPicker.DisplayDateEnd = DateTime.Today;

        if (postojeci != null)
        {
            Title = L.Get("EditVisitor");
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
        KupovineCount.Text = kupovine.Count == 0 ? L.Get("NoPurchases") : L.Get("PurchaseCount", kupovine.Count);
        ZeljeCount.Text = zelje.Count == 0 ? L.Get("EmptyWishlist") : L.Get("WishlistCount", zelje.Count);
        ProsecnaOcenaText.Text = L.Get("AverageRatingValue", posetilac.ProsecnaOcena);
        decimal ukupnaPotrosnja = posetilac.Kupovine.Sum(k => k.EfektivnaCena(_knjigaController.GetByISBN(k.ISBN)));
        UkupnaPotrosnjaText.Text = L.Get("TotalSpent", ukupnaPotrosnja);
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
                LocalizedMessageBox.Show(this, L.Get("PurchaseMissing"), L.Get("Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LocalizedMessageBox.Show(this, L.Get("CancelPurchaseFailed"),
                L.Get("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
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

        string title = L.Get("RemoveWishTitle");
        if (LocalizedMessageBox.Show(this, L.Get("RemoveWishQuestion", knjiga.Naziv, knjiga.ISBN),
                title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        try
        {
            if (!_posetilacController.RemoveZelja(_editingId, knjiga.ISBN))
            {
                Update();
                LocalizedMessageBox.Show(this, L.Get("RemoveWishFailed"), title,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LocalizedMessageBox.Show(this, L.Get("SaveRetry"),
                title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void InputChanged(object sender, TextChangedEventArgs e)
    {
        if (e.OriginalSource is DatePickerTextBox date)
        {
            _datumRodjenja = DateTime.TryParseExact(date.Text.Replace(" ", ""),
                ["d.M.yyyy", "d.M.yyyy.", "d/M/yyyy"], CultureInfo.InvariantCulture,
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
            error = L.Get("DuplicateVisitor");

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
                Feedback.Text = L.VisitorError(error);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = L.Get("SaveRetry");
        }
    }
}
