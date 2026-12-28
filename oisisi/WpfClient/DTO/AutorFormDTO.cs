using WpfClient.Localization;
using Core.Models;
using Core.Validation;

namespace WpfClient.DTO;

public record AutorFormDTO(string Ime, string Prezime, string BrojLicneKarte,
    DateTime DatumRodjenja, string Telefon, string Email, string Iskustvo, Adresa Adresa)
{
    public string Validate()
    {
        if (!AutorValidator.IsValidText(Ime) || !AutorValidator.IsValidText(Prezime))
            return L.Get("InvalidName");
        if (!AutorValidator.IsValidIdentityCard(BrojLicneKarte))
            return L.Get("InvalidId");
        if (!AutorValidator.IsValidBirthDate(DatumRodjenja))
            return L.Get("InvalidBirthDate");
        if (!AutorValidator.IsValidPhone(Telefon))
            return L.Get("InvalidPhone");
        if (!AutorValidator.IsValidEmail(Email))
            return L.Get("InvalidEmail");
        if (!int.TryParse(Iskustvo, out int years) || !AutorValidator.IsValidExperience(years, DatumRodjenja))
            return L.Get("InvalidExperience", AutorValidator.GetAge(DatumRodjenja));
        if (!AdresaValidator.IsValid(Adresa))
            return L.Get("InvalidAddress");
        return string.Empty;
    }

    public Autor ToAutor() => new(Ime, Prezime, DatumRodjenja, Adresa,
        Telefon, Email, BrojLicneKarte, int.Parse(Iskustvo));
}
