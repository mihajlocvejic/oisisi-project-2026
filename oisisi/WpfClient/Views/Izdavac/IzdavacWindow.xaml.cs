using WpfClient.Localization;
using Core.Controllers;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WpfClient.DTO;

namespace WpfClient.Views.Izdavac;

public partial class IzdavacWindow : Window
{
    private readonly IzdavacController _controller;

    public IzdavacWindow(IzdavacController izdavacController)
    {
        InitializeComponent();
        _controller = izdavacController;
        RefreshPublishers();
    }

    private void RefreshPublishers()
    {
        string? selected = (IzdavaciGrid.SelectedItem as IzdavacDTO)?.Sifra;
        var izdavaci = _controller.GetAll()
            .Select(izdavac => new IzdavacDTO(izdavac, _controller.GetAutoriIzdavaca(izdavac.Sifra).Count))
            .ToList();

        IzdavaciGrid.ItemsSource = izdavaci;
        IzdavaciGrid.SelectedItem = izdavaci.FirstOrDefault(i => i.Sifra == selected);
        BrojIzdavacaText.Text = L.Get("PublisherCount", izdavaci.Count);
    }

    private void IzdavaciGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        bool selected = IzdavaciGrid.SelectedItem is IzdavacDTO;
        PostaviSefaButton.IsEnabled = selected;
        KnjigeButton.IsEnabled = selected;
        AutoriButton.IsEnabled = selected;
    }

    private void Autori_Click(object sender, RoutedEventArgs e)
    {
        if (IzdavaciGrid.SelectedItem is not IzdavacDTO izdavac) return;
        var autori = _controller.GetAutoriIzdavaca(izdavac.Sifra)
            .OrderBy(a => a.Prezime).ThenBy(a => a.Ime)
            .Select(a => new AutorDTO(a)).ToList();
        var dialog = new IzdavacAutoriWindow(izdavac, autori) { Owner = this };
        dialog.ShowDialog();
    }

    private void Knjige_Click(object sender, RoutedEventArgs e)
    {
        if (IzdavaciGrid.SelectedItem is not IzdavacDTO izdavac) return;
        var knjige = _controller.GetKnjigeIzdavaca(izdavac.Sifra)
            .Select(k => new KnjigaDTO(k)).ToList();
        var dialog = new IzdavacKnjigeWindow(izdavac, knjige) { Owner = this };
        dialog.ShowDialog();
    }

    private void PostaviSefa_Click(object sender, RoutedEventArgs e)
    {
        if (IzdavaciGrid.SelectedItem is not IzdavacDTO izdavac) return;
        var dialog = new PostaviSefaDialog(_controller, izdavac.Sifra, izdavac.Naziv) { Owner = this };
        if (dialog.ShowDialog() == true)
            RefreshPublishers();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
