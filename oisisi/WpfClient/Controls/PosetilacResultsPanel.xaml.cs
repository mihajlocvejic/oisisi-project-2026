using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Core.Models;
using WpfClient.DTO;
using WpfClient.Utils;

namespace WpfClient.Controls;

public partial class PosetilacResultsPanel : UserControl
{
    private List<PosetilacDTO> _results = new();

    public PosetilacResultsPanel() => InitializeComponent();

    public void SetVisitors(IEnumerable<Posetilac> visitors, bool showAddress = true)
    {
        _results = visitors.Select(p => new PosetilacDTO(p)).ToList();
        AddressColumn.Visibility = showAddress ? Visibility.Visible : Visibility.Collapsed;
        ApplySearch();
    }

    private void ApplySearch()
    {
        var filter = PosetilacSearch.CreateFilter(SearchText.Text);
        ResultsGrid.ItemsSource = _results.Where(p => filter(p)).ToList();
    }

    private void Search_Click(object sender, RoutedEventArgs e) => ApplySearch();

    private void SearchText_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplySearch();
            e.Handled = true;
        }
    }
}
