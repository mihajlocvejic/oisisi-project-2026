using System.ComponentModel;
using System.Runtime.CompilerServices;
using Core.Models;

namespace WpfClient.DTO;

public class KnjigaDTO : INotifyPropertyChanged
{
    public KnjigaDTO(Knjiga knjiga)
    {
        Naziv = knjiga.Naziv;
        Zanr = knjiga.Zanr;
        ISBN = knjiga.ISBN;
        GodinaIzdanja = knjiga.GodinaIzdanja;
        Cena = knjiga.Cena;
    }

    public string ISBN { get; }
    public string Naziv { get; set => Set(ref field, value); }
    public string Zanr { get; set => Set(ref field, value); }
    public int GodinaIzdanja { get; set => Set(ref field, value); }
    public decimal Cena { get; set => Set(ref field, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T current, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(current, value))
            return;

        current = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}
