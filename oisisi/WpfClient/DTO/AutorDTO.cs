using System.ComponentModel;
using System.Runtime.CompilerServices;
using Core.Models;

namespace WpfClient.DTO;

public class AutorDTO : INotifyPropertyChanged
{
    public AutorDTO(Autor autor)
    {
        Ime = autor.Ime;
        Prezime = autor.Prezime;
        BrojLicneKarte = autor.BrojLicneKarte;
        DatumRodjenja = autor.DatumRodjenja;
        Email = autor.Email;
    }

    public string BrojLicneKarte { get; }
    public string Ime { get; set => Set(ref field, value); }
    public string Prezime { get; set => Set(ref field, value); }
    public DateTime DatumRodjenja { get; set => Set(ref field, value); }
    public string Email { get; set => Set(ref field, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T current, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(current, value))
            return;

        current = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}
