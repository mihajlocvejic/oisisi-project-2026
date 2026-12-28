using WpfClient.Localization;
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
            return L.Get("InvalidName");
        if (!PosetilacValidator.IsValidMembershipCard(BrojClanskeKarte))
            return L.Get("InvalidCard");
        if (DatumRodjenja is not DateTime datum || !PosetilacValidator.IsValidBirthDate(datum))
            return L.Get("InvalidVisitorBirthDate");
        if (!PosetilacValidator.IsValidPhone(Telefon))
            return L.Get("InvalidPhone");
        if (!PosetilacValidator.IsValidEmail(Email))
            return L.Get("InvalidEmail");
        if (!int.TryParse(GodinaClanstva, out int godina) || !PosetilacValidator.IsValidMembershipYear(godina))
            return L.Get("InvalidMembershipYear");
        if (Status is not StatusPosetioca status || !PosetilacValidator.IsValidStatus(status))
            return L.Get("SelectStatus");
        if (!AdresaValidator.IsValid(Adresa))
            return L.Get("InvalidAddress");
        return string.Empty;
    }

    public Posetilac ToPosetilac() => new(Ime, Prezime, DatumRodjenja!.Value, Adresa,
        Telefon, Email, BrojClanskeKarte, int.Parse(GodinaClanstva), Status!.Value);
}
