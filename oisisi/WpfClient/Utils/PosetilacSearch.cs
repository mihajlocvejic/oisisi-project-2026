using WpfClient.DTO;

namespace WpfClient.Utils;

public static class PosetilacSearch
{
    public static Predicate<PosetilacDTO> CreateFilter(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return _ => true;

        string[] parts = query.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Any(string.IsNullOrEmpty))
            return _ => false;

        return parts.Length switch
        {
            1 => p => Contains(p.Prezime, parts[0]),
            2 => p => Contains(p.Prezime, parts[0]) && Contains(p.Ime, parts[1]),
            3 => p => Contains(p.BrojClanskeKarte, parts[0]) && Contains(p.Ime, parts[1]) &&
                Contains(p.Prezime, parts[2]),
            _ => _ => false
        };
    }

    private static bool Contains(string value, string part) =>
        value.Contains(part, StringComparison.CurrentCultureIgnoreCase);
}
