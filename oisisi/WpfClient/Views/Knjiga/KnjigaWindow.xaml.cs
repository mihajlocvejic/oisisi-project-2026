using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using Core.Controllers;
using Core.Models;
using Core.Utils;
using AutorModel = Core.Models.Autor;
using IzdavacModel = Core.Models.Izdavac;
using KnjigaModel = Core.Models.Knjiga;

namespace WpfClient.Views.Knjiga
{
    public partial class KnjigaWindow : Window
    {
        private readonly KnjigaController _knjigaController;
        private readonly IzdavacController _izdavacController;
        private readonly KnjigaModel? _postojeca;

        public KnjigaWindow(
            KnjigaController knjigaController,
            IzdavacController izdavacController,
            KnjigaModel? postojeca = null)
        {
            InitializeComponent();

            _knjigaController = knjigaController;
            _izdavacController = izdavacController;
            _postojeca = postojeca;

            IzdavacComboBox.ItemsSource = _izdavacController.GetAll();
            AutoriListBox.ItemsSource = _izdavacController.GetAllAutori();

            if (_postojeca == null)
            {
                Title = "Dodavanje knjige";
                return;
            }

            Title = "Izmena knjige";
            ISBNTextBox.Text = _postojeca.ISBN;
            ISBNTextBox.IsReadOnly = true;
            NazivTextBox.Text = _postojeca.Naziv;
            ZanrTextBox.Text = _postojeca.Zanr;
            GodinaTextBox.Text = _postojeca.GodinaIzdanja.ToString();
            CenaTextBox.Text = _postojeca.Cena.ToString(CultureInfo.CurrentCulture);
            BrojStranaTextBox.Text = _postojeca.BrojStrana.ToString();

            IzdavacComboBox.SelectedItem = _izdavacController
                .GetAll()
                .FirstOrDefault(i =>
                    EntityComparison.SameIdentifier(
                        i.Sifra, _postojeca.SifraIzdavaca));

            AutoriListBox.IsEnabled = false;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(GodinaTextBox.Text, out int godina) ||
                !int.TryParse(BrojStranaTextBox.Text, out int brojStrana) ||
                !decimal.TryParse(
                    CenaTextBox.Text,
                    NumberStyles.Number,
                    CultureInfo.CurrentCulture,
                    out decimal cena))
            {
                ShowValidationError(
                    "Godina, cena ili broj strana nisu ispravni.");
                return;
            }

            if (IzdavacComboBox.SelectedItem is not IzdavacModel izdavac)
            {
                ShowValidationError("Izaberi izdavača.");
                return;
            }

            var knjiga = new KnjigaModel(
                ISBNTextBox.Text.Trim(),
                NazivTextBox.Text.Trim(),
                ZanrTextBox.Text.Trim(),
                godina,
                cena,
                brojStrana,
                izdavac.Sifra,
                _postojeca?.KupciClanskeKarte ?? new(),
                _postojeca?.ListaZeljaClanskeKarte ?? new());

            bool uspesno;

            if (_postojeca == null)
            {
                var autori = AutoriListBox.SelectedItems
                    .Cast<AutorModel>()
                    .Select(a => a.BrojLicneKarte)
                    .ToList();

                uspesno = _knjigaController.Add(knjiga, autori);
            }
            else
            {
                uspesno = _knjigaController.Update(
                    _postojeca.ISBN, knjiga);
            }

            if (!uspesno)
            {
                ShowValidationError(
                    "Knjiga nije sačuvana. Proveri ISBN i ostale podatke.");
                return;
            }

            DialogResult = true;
            Close();
        }

        private void ShowValidationError(string message)
        {
            MessageBox.Show(
                this,
                message,
                "Neispravan unos",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
