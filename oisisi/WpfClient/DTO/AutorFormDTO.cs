using Core.Models;
using Core.Validation;

namespace WpfClient.DTO;

public record AutorFormDTO(string Ime, string Prezime, string BrojLicneKarte,
    DateTime DatumRodjenja, string Telefon, string Email, string Iskustvo, Adresa Adresa)
{
    public string Validate()
    {
        if (!AutorValidator.IsValidText(Ime) || !AutorValidator.IsValidText(Prezime))
            return "Unesite ime i prezime bez znaka |.";
        if (!AutorValidator.IsValidIdentityCard(BrojLicneKarte))
            return "Unesite broj lične karte bez znaka |.";
        if (!AutorValidator.IsValidBirthDate(DatumRodjenja))
            return "Unesite ispravan datum rođenja do današnjeg dana.";
        if (!AutorValidator.IsValidPhone(Telefon))
            return "Telefon mora imati 6–15 cifara i može početi znakom +.";
        if (!AutorValidator.IsValidEmail(Email))
            return "Unesite ispravnu e-mail adresu.";
        if (!int.TryParse(Iskustvo, out int years) || !AutorValidator.IsValidExperience(years, DatumRodjenja))
            return $"Unesite broj godina iskustva od 0 do {AutorValidator.GetAge(DatumRodjenja)}.";
        if (!AdresaValidator.IsValid(Adresa))
            return "Izaberite adresu ili popunite sva polja nove adrese bez znaka |.";
        return string.Empty;
    }

    public Autor ToAutor() => new(Ime, Prezime, DatumRodjenja, Adresa,
        Telefon, Email, BrojLicneKarte, int.Parse(Iskustvo));
}
