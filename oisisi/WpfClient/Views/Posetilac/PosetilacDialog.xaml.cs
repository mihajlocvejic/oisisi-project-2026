using System;
using System.Windows;
using Core.Controllers;
using Core.Models;
using PosetilacModel = Core.Models.Posetilac;

namespace WpfClient.Views.Posetilac
{
    public partial class PosetilacDialog : Window
    {
        private readonly PosetilacController _posetilacController;
        private readonly AdresaController _adresaController;
        private readonly PosetilacModel? _postojeci;

        public PosetilacDialog(
            PosetilacController posetilacController,
            AdresaController adresaController,
            PosetilacModel? postojeci = null)
        {
            InitializeComponent();

            _posetilacController = posetilacController;
            _adresaController = adresaController;
            _postojeci = postojeci;

            AdresaComboBox.ItemsSource = _adresaController.GetAll();
            StatusComboBox.ItemsSource = Enum.GetValues<StatusPosetioca>();

            if (_postojeci != null)
            {
                Title = "Izmena posetioca";
                BrojClanskeKarteTextBox.Text = _postojeci.BrojClanskeKarte;
                BrojClanskeKarteTextBox.IsReadOnly = true;
                ImeTextBox.Text = _postojeci.Ime;
                PrezimeTextBox.Text = _postojeci.Prezime;
                DatumRodjenjaPicker.SelectedDate = _postojeci.DatumRodjenja;
                TelefonTextBox.Text = _postojeci.KontaktTelefon;
                EmailTextBox.Text = _postojeci.Email;
                GodinaClanstvaTextBox.Text =
                    _postojeci.GodinaClanstva.ToString();
                StatusComboBox.SelectedItem = _postojeci.Status;
                AdresaComboBox.SelectedItem = _postojeci.Adresa;
            }
            else
            {
                Title = "Dodavanje posetioca";
                DatumRodjenjaPicker.SelectedDate = DateTime.Today;
                StatusComboBox.SelectedItem = StatusPosetioca.R;

                if (AdresaComboBox.Items.Count > 0)
                    AdresaComboBox.SelectedIndex = 0;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(
                    GodinaClanstvaTextBox.Text,
                    out int godinaClanstva))
            {
                MessageBox.Show(
                    "Godina članstva mora biti ceo broj.",
                    "Neispravan unos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (DatumRodjenjaPicker.SelectedDate is not DateTime datumRodjenja ||
                AdresaComboBox.SelectedItem is not Adresa adresa ||
                StatusComboBox.SelectedItem is not StatusPosetioca status)
            {
                MessageBox.Show(
                    "Izaberi datum rođenja, adresu i status.",
                    "Nedostaju podaci",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var posetilac = new PosetilacModel(
                ImeTextBox.Text.Trim(),
                PrezimeTextBox.Text.Trim(),
                datumRodjenja,
                adresa,
                TelefonTextBox.Text.Trim(),
                EmailTextBox.Text.Trim(),
                BrojClanskeKarteTextBox.Text.Trim(),
                godinaClanstva,
                status);

            bool uspeh = _postojeci == null
                ? _posetilacController.Add(posetilac)
                : _posetilacController.Update(
                    _postojeci.BrojClanskeKarte, posetilac);

            if (!uspeh)
            {
                MessageBox.Show(
                    "Podaci nisu sačuvani. Proveri ispravnost unosa i broj članske karte.",
                    "Greška",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;
            Close();
        }
    }
}