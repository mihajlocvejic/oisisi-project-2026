using Core.Models;

namespace Core.Validation
{
    public static class IzdavacValidator
    {
        public static bool IsValidText(string value) => CsvFieldValidator.IsValidRequired(value);

        public static bool IsValid(Izdavac? izdavac)
        {
            return izdavac != null
                && IsValidText(izdavac.Sifra)
                && IsValidText(izdavac.Naziv)
                && (izdavac.SefIzdavaca == null
                    || izdavac.SefIzdavaca.GodineIskustva >= 5);
        }
    }
}