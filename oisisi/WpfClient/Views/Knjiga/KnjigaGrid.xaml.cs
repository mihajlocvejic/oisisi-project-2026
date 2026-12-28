using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using Core.Observer;
using Core.Utils;
using WpfClient.DTO;

namespace WpfClient.Views.Knjiga;

public partial class KnjigaGrid : DataGrid, IObserver
{
    private KnjigaController? _controller;
    private Predicate<KnjigaDTO> _filter = _ => true;
    public ObservableCollection<KnjigaDTO> Knjige { get; } = new();

    public KnjigaGrid()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += (_, _) => _controller?.Unsubscribe(this);
    }

    public void Connect(KnjigaController controller)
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

    public void ApplySearch(string query)
    {
        string title = query.Trim();
        string isbn = title.Replace("-", "").Replace(" ", "");
        _filter = book => book.Naziv.Contains(title, StringComparison.CurrentCultureIgnoreCase)
            || (isbn.Length > 0 && book.ISBN.Replace("-", "").Contains(isbn, StringComparison.OrdinalIgnoreCase));
        Update();
    }

    public void Update()
    {
        if (_controller == null)
            return;

        string? selectedIsbn = (SelectedItem as KnjigaDTO)?.ISBN;
        Knjige.Clear();
        foreach (var knjiga in _controller.GetAll())
        {
            var dto = new KnjigaDTO(knjiga);
            if (_filter(dto))
                Knjige.Add(dto);
        }

        if (selectedIsbn != null)
            SelectedItem = Knjige.FirstOrDefault(book =>
                EntityComparison.SameISBN(book.ISBN, selectedIsbn));
    }
}
