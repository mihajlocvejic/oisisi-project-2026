using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using Core.Observer;
using Core.Utils;
using WpfClient.DTO;
using WpfClient.Utils;

namespace WpfClient.Views.Autor;

public partial class AutorGrid : DataGrid, IObserver
{
    private AutorController? _controller;
    public GridPages<AutorDTO> Pages { get; }
    public ObservableCollection<AutorDTO> Autori { get; } = new();

    public AutorGrid()
    {
        Pages = new(this, Autori, (left, right) => EntityComparison.SameIdentifier(left.BrojLicneKarte, right.BrojLicneKarte));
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

    public void ApplySearch(string query)
    {
        var parts = query.Split(',', StringSplitOptions.TrimEntries);
        Pages.ApplySearch(parts switch
        {
            [""] => _ => true,
            [var surname] => a => a.Prezime.Contains(surname, StringComparison.CurrentCultureIgnoreCase),
            [var surname, var name] when surname.Length > 0 && name.Length > 0 =>
                a => a.Prezime.Contains(surname, StringComparison.CurrentCultureIgnoreCase)
                    && a.Ime.Contains(name, StringComparison.CurrentCultureIgnoreCase),
            _ => _ => false
        });
    }

    public void Update()
    {
        if (_controller == null)
            return;

        Pages.SetRows(_controller.GetAll().Select(autor => new AutorDTO(autor)));
    }
}
