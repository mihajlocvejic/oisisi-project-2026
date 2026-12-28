using System.ComponentModel;
using System.Runtime.CompilerServices;
using Core.Models;

namespace WpfClient.DTO;

public class PosetilacDTO : INotifyPropertyChanged
{
    public PosetilacDTO(Posetilac posetilac)
    {
        BrojClanskeKarte = posetilac.BrojClanskeKarte;
        Ime = posetilac.Ime;
        Prezime = posetilac.Prezime;
        Adresa = posetilac.Adresa.ToString();
        Status = posetilac.Status.ToString();
        GodinaClanstva = posetilac.GodinaClanstva;
        ProsecnaOcena = posetilac.ProsecnaOcena;
    }

    public string BrojClanskeKarte { get; }
    public string Ime { get; set => Set(ref field, value); }
    public string Prezime { get; set => Set(ref field, value); }
    public string Adresa { get; set => Set(ref field, value); }
    public string Status { get; set => Set(ref field, value); }
    public int GodinaClanstva { get; set => Set(ref field, value); }
    public double ProsecnaOcena { get; set => Set(ref field, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(
        ref T current,
        T value,
        [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(current, value))
            return;

        current = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}