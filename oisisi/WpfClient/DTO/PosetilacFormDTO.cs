using Core.Models;
using Core.Validation;

namespace WpfClient.DTO;

public record PosetilacFormDTO(string Ime, string Prezime, string BrojClanskeKarte,
    DateTime? DatumRodjenja, string Telefon, string Email, string GodinaClanstva,
    StatusPosetioca? Status, Adresa Adresa)
{
    public string Validate()
    {
        if (!PosetilacValidator.IsValidText(Ime) || !PosetilacValidator.IsValidText(Prezime))
            return "Unesite ime i prezime bez znaka |.";
        if (!PosetilacValidator.IsValidMembershipCard(BrojClanskeKarte))
            return "Broj članske karte mora biti u formatu SK-1-2026.";
        if (DatumRodjenja is not DateTime datum || !PosetilacValidator.IsValidBirthDate(datum))
            return "Unesite ispravan datum rođenja, najkasnije današnji datum.";
        if (!PosetilacValidator.IsValidPhone(Telefon))
            return "Telefon mora imati 6–15 cifara i može početi znakom +.";
        if (!PosetilacValidator.IsValidEmail(Email))
            return "Unesite ispravnu e-mail adresu.";
        if (!int.TryParse(GodinaClanstva, out int godina) || !PosetilacValidator.IsValidMembershipYear(godina))
            return "Godina članstva mora biti pozitivan ceo broj.";
        if (Status is not StatusPosetioca status || !PosetilacValidator.IsValidStatus(status))
            return "Izaberite status posetioca.";
        if (!AdresaValidator.IsValid(Adresa))
            return "Izaberite adresu ili popunite sva polja nove adrese bez znaka |.";
        return string.Empty;
    }

    public Posetilac ToPosetilac() => new(Ime, Prezime, DatumRodjenja!.Value, Adresa,
        Telefon, Email, BrojClanskeKarte, int.Parse(GodinaClanstva), Status!.Value);
}
