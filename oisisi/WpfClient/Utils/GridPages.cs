using WpfClient.Localization;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;

namespace WpfClient.Utils;

public sealed class GridPages<T> : INotifyPropertyChanged where T : class
{
    private const int PageSize = 16;
    private readonly List<T> _rows = new();
    private readonly ListCollectionView _view;
    private readonly ObservableCollection<T> _visible;
    private readonly DataGrid _grid;
    private readonly Func<T, T, bool> _sameId;
    private int _page = 1;
    private int TotalPages => Math.Max(1, (_view.Count + PageSize - 1) / PageSize);

    public bool CanGoPrevious => _page > 1;
    public bool CanGoNext => _page < TotalPages;
    public string PageLabel => L.Get("PageLabel", _page, TotalPages);

    public void RefreshPageLabel() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PageLabel)));
    public event PropertyChangedEventHandler? PropertyChanged;

    public GridPages(DataGrid grid, ObservableCollection<T> visible, Func<T, T, bool> sameId)
    {
        _grid = grid;
        _visible = visible;
        _sameId = sameId;
        _view = new ListCollectionView(_rows);
        grid.Sorting += OnSorting;
    }

    public void SetRows(IEnumerable<T> rows)
    {
        _rows.Clear();
        _rows.AddRange(rows);
        _view.Refresh();
        ShowPage(_page);
    }

    public void ApplySearch(Predicate<T> filter)
    {
        _view.Filter = row => filter((T)row);
        ShowPage(1);
    }

    public void PreviousPage() => ShowPage(_page - 1);
    public void NextPage() => ShowPage(_page + 1);

    private void OnSorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        var direction = e.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending : ListSortDirection.Ascending;
        using (_view.DeferRefresh())
        {
            _view.SortDescriptions.Clear();
            _view.SortDescriptions.Add(new SortDescription(e.Column.SortMemberPath, direction));
        }
        foreach (var column in _grid.Columns)
            column.SortDirection = column == e.Column ? direction : null;
        ShowPage(1);
    }

    private void ShowPage(int page)
    {
        _page = Math.Clamp(page, 1, TotalPages);
        var selected = _grid.SelectedItem as T;
        _visible.Clear();
        int start = (_page - 1) * PageSize;
        for (int i = start; i < Math.Min(start + PageSize, _view.Count); i++)
            _visible.Add((T)_view.GetItemAt(i));

        if (selected != null)
            _grid.SelectedItem = _visible.FirstOrDefault(row => _sameId(row, selected));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }
}
