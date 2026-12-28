using WpfClient.Localization;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using Core.Observer;
using Core.Utils;
using WpfClient.DTO;
using WpfClient.Utils;

namespace WpfClient.Views.Posetilac;

public partial class PosetilacGrid : DataGrid, IObserver, INotifyPropertyChanged
{
    private const int PageSize = 16;
    private PosetilacController? _controller;
    private List<PosetilacDTO> _allVisitors = new();
    private Predicate<PosetilacDTO> _filter = _ => true;
    private string? _sortProperty;
    private ListSortDirection _sortDirection;
    private int _page = 1;
    private int _totalPages = 1;

    public ObservableCollection<PosetilacDTO> Posetioci { get; } = new();
    public bool CanGoPrevious => _page > 1;
    public bool CanGoNext => _page < _totalPages;
    public string PageLabel => L.Get("PageLabel", _page, _totalPages);
    public event PropertyChangedEventHandler? PropertyChanged;

    public PosetilacGrid()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += (_, _) => _controller?.Unsubscribe(this);
        Sorting += OnSorting;
    }

    public void RefreshPageLabel() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PageLabel)));

    public void Connect(PosetilacController controller)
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

    public void ApplySearch(string? query)
    {
        _filter = PosetilacSearch.CreateFilter(query);
        _page = 1;
        RefreshPage();
    }

    public void PreviousPage()
    {
        if (!CanGoPrevious) return;
        _page--;
        RefreshPage();
    }

    public void NextPage()
    {
        if (!CanGoNext) return;
        _page++;
        RefreshPage();
    }

    public void Update()
    {
        if (_controller == null)
            return;

        _allVisitors = _controller.GetAll().Select(p => new PosetilacDTO(p)).ToList();
        RefreshPage();
    }

    private void OnSorting(object sender, DataGridSortingEventArgs e)
    {
        // WPF ne sme da sortira samo trenutnu stranicu.
        e.Handled = true;
        string property = e.Column.SortMemberPath;
        _sortDirection = _sortProperty == property && _sortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending : ListSortDirection.Ascending;
        _sortProperty = property;
        _page = 1;
        RefreshPage();
    }

    private IEnumerable<PosetilacDTO> SortVisitors(IEnumerable<PosetilacDTO> visitors)
    {
        return _sortProperty switch
        {
            nameof(PosetilacDTO.BrojClanskeKarte) => Order(visitors, p => CardKey(p.BrojClanskeKarte)),
            nameof(PosetilacDTO.Ime) => Order(visitors, p => p.Ime),
            nameof(PosetilacDTO.Prezime) => Order(visitors, p => p.Prezime),
            nameof(PosetilacDTO.Adresa) => Order(visitors, p => p.Adresa),
            nameof(PosetilacDTO.GodinaClanstva) => Order(visitors, p => p.GodinaClanstva),
            nameof(PosetilacDTO.Status) => Order(visitors, p => p.Status),
            nameof(PosetilacDTO.ProsecnaOcena) => Order(visitors, p => p.ProsecnaOcena),
            _ => visitors
        };
    }

    private IEnumerable<PosetilacDTO> Order<TKey>(IEnumerable<PosetilacDTO> visitors, Func<PosetilacDTO, TKey> key) =>
        _sortDirection == ListSortDirection.Ascending ? visitors.OrderBy(key) : visitors.OrderByDescending(key);

    // SK-2-2026 ide pre SK-10-2026, a godina razresava isti broj.
    private static (BigInteger Number, int Year, string Card) CardKey(string card)
    {
        var parts = card.Split('-');
        if (parts.Length == 3 && BigInteger.TryParse(parts[1], out var number) && int.TryParse(parts[2], out var year))
            return (number, year, card);
        return (BigInteger.Zero, 0, card);
    }

    private void RefreshPage()
    {
        string? selectedId = (SelectedItem as PosetilacDTO)?.BrojClanskeKarte;
        var visitors = SortVisitors(_allVisitors.Where(p => _filter(p))).ToList();
        _totalPages = Math.Max(1, (visitors.Count + PageSize - 1) / PageSize);
        _page = Math.Clamp(_page, 1, _totalPages);

        Posetioci.Clear();
        foreach (var posetilac in visitors.Skip((_page - 1) * PageSize).Take(PageSize))
            Posetioci.Add(posetilac);

        if (selectedId != null)
            SelectedItem = Posetioci.FirstOrDefault(p => EntityComparison.SameIdentifier(p.BrojClanskeKarte, selectedId));

        foreach (var column in Columns)
            column.SortDirection = column.SortMemberPath == _sortProperty ? _sortDirection : null;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PageLabel)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanGoPrevious)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanGoNext)));
    }
}
