using Core.Models;

namespace WpfClient.DTO;

public class IzdavacDTO
{
    public IzdavacDTO(Izdavac izdavac)
    {
        Sifra = izdavac.Sifra;
        Naziv = izdavac.Naziv;
        SefIzdavaca = izdavac.SefIzdavaca is Autor sef
            ? $"{sef.Ime} {sef.Prezime}"
            : "Nije postavljen";
        BrojAutora = izdavac.Autori.Count;
        BrojKnjiga = izdavac.Knjige.Count;
    }

    public string Sifra { get; }
    public string Naziv { get; }
    public string SefIzdavaca { get; }
    public int BrojAutora { get; }
    public int BrojKnjiga { get; }
}
