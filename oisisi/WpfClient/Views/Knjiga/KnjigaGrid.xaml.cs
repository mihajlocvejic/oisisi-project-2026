using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using Core.Observer;
using Core.Utils;
using WpfClient.DTO;
using WpfClient.Utils;

namespace WpfClient.Views.Knjiga;

public partial class KnjigaGrid : DataGrid, IObserver
{
    private KnjigaController? _controller;
    public GridPages<KnjigaDTO> Pages { get; }
    public ObservableCollection<KnjigaDTO> Knjige { get; } = new();

    public KnjigaGrid()
    {
        Pages = new(this, Knjige, (left, right) => EntityComparison.SameISBN(left.ISBN, right.ISBN));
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
        Pages.ApplySearch(book => book.Naziv.Contains(title, StringComparison.CurrentCultureIgnoreCase)
            || (isbn.Length > 0 && book.ISBN.Replace("-", "").Contains(isbn, StringComparison.OrdinalIgnoreCase)));
    }

    public void Update()
    {
        if (_controller == null)
            return;

        Pages.SetRows(_controller.GetAll().Select(knjiga => new KnjigaDTO(knjiga)));
    }
}
