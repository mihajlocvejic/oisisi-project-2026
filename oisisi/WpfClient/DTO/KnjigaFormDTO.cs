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
            return "Unesite ispravan ISBN-10 ili ISBN-13.";
        if (!KnjigaValidator.IsValidText(Naziv))
            return "Unesite naziv knjige bez znaka |.";
        if (!KnjigaValidator.IsValidText(Zanr))
            return "Unesite žanr knjige bez znaka |.";
        if (!int.TryParse(GodinaIzdanja, out int godina) || !KnjigaValidator.IsValidYear(godina))
            return $"Godina izdanja mora biti između 1450. i {DateTime.Today.Year}.";
        if (!decimal.TryParse(Cena, PriceStyles, CultureInfo.CurrentCulture, out decimal cena)
            || !KnjigaValidator.IsValidPrice(cena))
            return $"Cena mora biti nenegativan broj, npr. {1200.50m.ToString("F2", CultureInfo.CurrentCulture)} (bez separatora hiljada).";
        if (!int.TryParse(BrojStrana, out int brojStrana) || !KnjigaValidator.IsValidPageCount(brojStrana))
            return "Broj strana mora biti pozitivan ceo broj.";
        if (!KnjigaValidator.IsValidPublisherCode(SifraIzdavaca))
            return "Izaberite izdavača.";
        return string.Empty;
    }

    public Knjiga ToKnjiga(Knjiga? postojeca = null) => new(ISBN, Naziv, Zanr,
        int.Parse(GodinaIzdanja), decimal.Parse(Cena, PriceStyles, CultureInfo.CurrentCulture),
        int.Parse(BrojStrana), SifraIzdavaca!, postojeca?.KupciClanskeKarte ?? new(),
        postojeca?.ListaZeljaClanskeKarte ?? new());
}
