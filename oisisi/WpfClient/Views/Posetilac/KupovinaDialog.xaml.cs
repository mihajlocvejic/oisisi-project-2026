using WpfClient.Localization;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Core.Controllers;
using Core.Validation;
using WpfClient.DTO;

namespace WpfClient.Views.Posetilac;

public partial class KupovinaDialog : Window
{
    private readonly PosetilacController _controller;
    private readonly string _brojClanskeKarte;
    private readonly string _isbn;
    private DateTime _datum;

    public KupovinaDialog(PosetilacController controller, string brojClanskeKarte, ZeljenaKnjigaDTO knjiga)
    {
        InitializeComponent();
        Language = L.DateLanguage;
        Datum.Language = L.DateLanguage;
        _controller = controller;
        _brojClanskeKarte = brojClanskeKarte;
        _isbn = knjiga.ISBN;
        DataContext = knjiga;
        Ocena.ItemsSource = Enumerable.Range(1, 5);
        Datum.DisplayDateEnd = DateTime.Today;
        Datum.DateValidationError += (_, e) => e.ThrowException = false;
        Datum.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(DateTextChanged), true);
    }

    private void DateTextChanged(object sender, TextChangedEventArgs e)
    {
        if (e.OriginalSource is not DatePickerTextBox box)
            return;

        DateTime.TryParseExact(box.Text.Replace(" ", ""), ["d.M.yyyy", "d.M.yyyy.", "d/M/yyyy"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out _datum);
        ValidateForm();
    }

    private void InputChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender == Datum)
            _datum = Datum.SelectedDate ?? default;
        ValidateForm();
    }

    private void ValidateForm()
    {
        bool validDate = KupovinaValidator.IsValidPurchaseDate(_datum);
        Feedback.Text = validDate ? "" : L.Get("InvalidPurchaseDate");
        Potvrdi.IsEnabled = validDate && Ocena.SelectedItem is int ocena && KupovinaValidator.IsValidRating(ocena);
    }

    private void Potvrdi_Click(object sender, RoutedEventArgs e)
    {
        if (!Potvrdi.IsEnabled || Ocena.SelectedItem is not int ocena)
            return;

        try
        {
            if (_controller.UpisiKupovinu(_brojClanskeKarte, _isbn, _datum, ocena))
                DialogResult = true;
            else
                Feedback.Text = L.Get("PurchaseUnavailable");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Feedback.Text = ex.Data.Contains("RollbackError")
                ? L.Get("WishlistRollbackFailed")
                : L.Get("PurchaseSaveFailed");
        }
    }
}
