using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using Core.Observer;
using Core.Utils;
using WpfClient.DTO;

namespace WpfClient.Views.Autor;

public partial class AutorGrid : DataGrid, IObserver
{
    private AutorController? _controller;
    public ObservableCollection<AutorDTO> Autori { get; } = new();

    public AutorGrid()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += (_, _) => _controller?.Unsubscribe(this);
    }

    public void Connect(AutorController controller)
    {
        _controller?.Unsubscribe(this);
        _controller = controller;
        if (IsLoaded)
            SubscribeAndRefresh();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => SubscribeAndRefresh();

    private void SubscribeAndRefresh()
    {
        _controller?.Subscribe(this);
        Update();
    }

    public void Update()
    {
        if (_controller == null)
            return;

        string? selectedId = (SelectedItem as AutorDTO)?.BrojLicneKarte;
        Autori.Clear();
        foreach (var autor in _controller.GetAll())
            Autori.Add(new AutorDTO(autor));

        if (selectedId != null)
            SelectedItem = Autori.FirstOrDefault(a =>
                EntityComparison.SameIdentifier(a.BrojLicneKarte, selectedId));
    }
}
