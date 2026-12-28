using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using Core.Observer;
using Core.Utils;
using WpfClient.DTO;
using WpfClient.Utils;

namespace WpfClient.Views.Posetilac;

public partial class PosetilacGrid : DataGrid, IObserver
{
    private PosetilacController? _controller;

    public ObservableCollection<PosetilacDTO> Posetioci { get; } = new();

    public PosetilacGrid()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += (_, _) => _controller?.Unsubscribe(this);
    }

    public void Connect(PosetilacController controller)
    {
        _controller?.Unsubscribe(this);
        _controller = controller;

        if (IsLoaded)
            SubscribeAndRefresh();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SubscribeAndRefresh();
    }

    private void SubscribeAndRefresh()
    {
        _controller?.Subscribe(this);
        Update();
    }

    public void ApplySearch(string? query)
    {
        var filter = PosetilacSearch.CreateFilter(query);
        Items.Filter = string.IsNullOrWhiteSpace(query) ? null :
            item => item is PosetilacDTO posetilac && filter(posetilac);
    }

    public void Update()
    {
        if (_controller == null)
            return;

        string? selectedId =
            (SelectedItem as PosetilacDTO)?.BrojClanskeKarte;

        Posetioci.Clear();

        foreach (var posetilac in _controller.GetAll())
            Posetioci.Add(new PosetilacDTO(posetilac));

        if (selectedId != null)
        {
            SelectedItem = Posetioci.FirstOrDefault(p =>
                EntityComparison.SameIdentifier(
                    p.BrojClanskeKarte,
                    selectedId));
        }
    }
}