using WpfClient.Localization;
using System.Windows;
using WpfClient.DTO;

namespace WpfClient.Views.Izdavac;

public partial class IzdavacKnjigeWindow : Window
{
    public IzdavacKnjigeWindow(IzdavacDTO izdavac, List<KnjigaDTO> knjige)
    {
        InitializeComponent();
        Language = L.DateLanguage;
        IzdavacText.Text = L.Get("PublisherLabel", izdavac.Naziv, izdavac.Sifra);
        KnjigeGrid.ItemsSource = knjige;
        BrojKnjiga.Text = knjige.Count == 0 ? L.Get("NoPublisherBooks") : L.Get("BookCountValue", knjige.Count);
    }
}
