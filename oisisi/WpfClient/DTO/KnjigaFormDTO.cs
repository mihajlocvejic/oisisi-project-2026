using WpfClient.Localization;
using System.Globalization;
using Core.Models;
using Core.Validation;

namespace WpfClient.DTO;

public record KnjigaFormDTO(string ISBN, string Naziv, string Zanr, string GodinaIzdanja,
    string Cena, string BrojStrana, string? SifraIzdavaca)
{
    private const NumberStyles PriceStyles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    public string Validate()
    {
        if (!KnjigaValidator.IsValidISBN(ISBN))
            return L.Get("InvalidIsbn");
        if (!KnjigaValidator.IsValidText(Naziv))
            return L.Get("InvalidTitle");
        if (!KnjigaValidator.IsValidText(Zanr))
            return L.Get("InvalidGenre");
        if (!int.TryParse(GodinaIzdanja, out int godina) || !KnjigaValidator.IsValidYear(godina))
            return L.Get("InvalidPublicationYear", DateTime.Today.Year);
        if (!decimal.TryParse(Cena, PriceStyles, CultureInfo.CurrentCulture, out decimal cena)
            || !KnjigaValidator.IsValidPrice(cena))
            return L.Get("InvalidPrice", 1200.50m.ToString("F2", CultureInfo.CurrentCulture));
        if (!int.TryParse(BrojStrana, out int brojStrana) || !KnjigaValidator.IsValidPageCount(brojStrana))
            return L.Get("InvalidPages");
        if (!KnjigaValidator.IsValidPublisherCode(SifraIzdavaca))
            return L.Get("SelectPublisher");
        return string.Empty;
    }

    public Knjiga ToKnjiga(Knjiga? postojeca = null) => new(ISBN, Naziv, Zanr,
        int.Parse(GodinaIzdanja), decimal.Parse(Cena, PriceStyles, CultureInfo.CurrentCulture),
        int.Parse(BrojStrana), SifraIzdavaca!, postojeca?.KupciClanskeKarte ?? new(),
        postojeca?.ListaZeljaClanskeKarte ?? new());
}
