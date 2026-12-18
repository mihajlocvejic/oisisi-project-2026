using Core.Controllers;
using System.Linq;
using System.Windows;
using WpfClient.DTO;

namespace WpfClient.Views.Izdavac;

public partial class IzdavacWindow : Window
{
    public IzdavacWindow(IzdavacController izdavacController)
    {
        InitializeComponent();

        var izdavaci = izdavacController.GetAll()
            .Select(izdavac => new IzdavacDTO(izdavac))
            .ToList();

        IzdavaciGrid.ItemsSource = izdavaci;
        BrojIzdavacaText.Text = $"Broj izdavača: {izdavaci.Count}";
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
