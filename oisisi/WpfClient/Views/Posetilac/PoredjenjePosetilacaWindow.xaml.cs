using System.Windows;
using System.Windows.Controls;
using Core.Controllers;
using Core.Utils;
using KnjigaModel = Core.Models.Knjiga;

namespace WpfClient.Views.Posetilac;

public partial class PoredjenjePosetilacaWindow : Window
{
    private readonly PosetilacController _visitors;
    private readonly List<KnjigaModel> _books;

    public PoredjenjePosetilacaWindow(PosetilacController visitors, KnjigaController books)
    {
        InitializeComponent();
        _visitors = visitors;
        _books = books.GetAll();
        FirstBook.ItemsSource = _books;
    }

    private void FirstBook_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var first = FirstBook.SelectedItem as KnjigaModel;
        SecondBook.SelectedItem = null;
        SecondBook.ItemsSource = first == null ? null : _books.Where(k => !EntityComparison.SameISBN(k.ISBN, first.ISBN)).ToList();
        SecondBook.IsEnabled = first != null;
        UpdateSelection();
    }

    private void SecondBook_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSelection();

    private void UpdateSelection()
    {
        CompareButton.IsEnabled = FirstBook.SelectedItem is KnjigaModel first &&
            SecondBook.SelectedItem is KnjigaModel second && !EntityComparison.SameISBN(first.ISBN, second.ISBN);
        ResultTabs.Visibility = Visibility.Hidden;
    }

    private void Compare_Click(object sender, RoutedEventArgs e)
    {
        if (FirstBook.SelectedItem is not KnjigaModel first || SecondBook.SelectedItem is not KnjigaModel second ||
            EntityComparison.SameISBN(first.ISBN, second.ISBN)) return;
        BothWishes.SetVisitors(_visitors.GetPosetiociSaObeZelje(first.ISBN, second.ISBN), false);
        OnlyFirstPurchased.SetVisitors(_visitors.GetPosetiociKupiliPrvuNeDrugu(first.ISBN, second.ISBN), false);
        ResultTabs.Visibility = Visibility.Visible;
        ResultTabs.SelectedIndex = 0;
    }
}
