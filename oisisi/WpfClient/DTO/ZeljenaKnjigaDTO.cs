using Core.Models;

namespace WpfClient.DTO;

public record ZeljenaKnjigaDTO(string ISBN, string Naziv, string? Zanr,
    int? GodinaIzdanja, decimal? Cena)
{
    public ZeljenaKnjigaDTO(string isbn, Knjiga? knjiga)
        : this(isbn, knjiga?.Naziv ?? "Knjiga nije pronađena", knjiga?.Zanr,
            knjiga?.GodinaIzdanja, knjiga?.Cena)
    {
    }
}
