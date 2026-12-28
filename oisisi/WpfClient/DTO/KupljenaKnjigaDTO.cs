using WpfClient.Localization;
using Core.Models;

namespace WpfClient.DTO;

public record KupljenaKnjigaDTO(int Id, string ISBN, string Naziv,
    DateTime DatumKupovine, int Ocena, string Komentar)
{
    public KupljenaKnjigaDTO(Kupovina kupovina, Knjiga? knjiga)
        : this(kupovina.Id, kupovina.ISBN, knjiga?.Naziv ?? L.Get("BookMissing"),
            kupovina.DatumKupovine, kupovina.Ocena, kupovina.Komentar)
    {
    }
}
