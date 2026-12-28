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
            .Select(izdavac => new IzdavacDTO(izdavac))
            .ToList();

        IzdavaciGrid.ItemsSource = izdavaci;
        IzdavaciGrid.SelectedItem = izdavaci.FirstOrDefault(i => i.Sifra == selected);
        BrojIzdavacaText.Text = L.Get("PublisherCount", izdavaci.Count);
    }

    private void IzdavaciGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        PostaviSefaButton.IsEnabled = IzdavaciGrid.SelectedItem is IzdavacDTO;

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
