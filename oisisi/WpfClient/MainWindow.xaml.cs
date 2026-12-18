using Core;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using WpfClient.DTO;

namespace WpfClient
{
    public partial class MainWindow : Window
    {
        private readonly ApplicationContext _context;
        private readonly DispatcherTimer _timer = new();

        public MainWindow()
        {
            InitializeComponent();

            Width = SystemParameters.PrimaryScreenWidth * 0.75;
            Height = SystemParameters.PrimaryScreenHeight * 0.75;

            _context = new ApplicationContext();

            AutoriGrid.Connect(_context.AutorController);
            KnjigeGrid.Connect(_context.KnjigaController);
            PosetiociGrid.Connect(_context.PosetilacController);

            Loaded += (sender, e) =>
            {
                EntityTabs.SelectionChanged += EntityTabs_SelectionChanged;
                UpdateActiveTabStatus();
            };

            UpdateDateTime();

            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (sender, e) => UpdateDateTime();
            _timer.Start();

            Closed += (sender, e) => _timer.Stop();
        }

        private void New_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = AutoriTab?.IsSelected == true;
        }

        private void New_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (!AutoriTab.IsSelected) return;
            ShowAuthorDialog(null);
        }

        private void Delete_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = (AutoriTab?.IsSelected == true && AutoriGrid.SelectedItem is AutorDTO)
                || (KnjigeTab?.IsSelected == true && KnjigeGrid.SelectedItem is KnjigaDTO);
        }

        private void Delete_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (KnjigeTab.IsSelected && KnjigeGrid.SelectedItem is KnjigaDTO book)
            {
                ConfirmDelete("Brisanje knjige",
                    $"Da li želite da obrišete knjigu „{book.Naziv}“ (ISBN: {book.ISBN})?\n\n" +
                    "Biće uklonjene i sve kupovine ove knjige, unosi na listama želja i veze sa autorima. " +
                    "Autori ostaju u sistemu.",
                    () => _context.KnjigaController.Remove(book.ISBN), KnjigeGrid.Update);
            }
            else if (AutoriTab.IsSelected && AutoriGrid.SelectedItem is AutorDTO row)
            {
                ConfirmDelete("Brisanje autora",
                    $"Da li želite da obrišete autora {row.Ime} {row.Prezime} " +
                    $"(broj lične karte: {row.BrojLicneKarte})?\n\n" +
                    "Veze sa knjigama i izdavačima biće uklonjene. Knjige ostaju u sistemu.",
                    () => _context.AutorController.Remove(row.BrojLicneKarte), AutoriGrid.Update);
            }
        }

        private void ConfirmDelete(string title, string question, Func<bool> remove, Action refresh)
        {
            if (MessageBox.Show(this, question, title, MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            try
            {
                if (!remove())
                {
                    refresh();
                    MessageBox.Show(this, "Brisanje nije završeno. Proverite izabrani red.", title,
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Nisu sačuvane sve izmene. Proverite pristup CSV datotekama " +
                    "i stanje povezanih podataka.", title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Edit_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = AutoriTab?.IsSelected == true && AutoriGrid.SelectedItem is DTO.AutorDTO;
        }

        private void Edit_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (!AutoriTab.IsSelected || AutoriGrid.SelectedItem is not DTO.AutorDTO row) return;
            var author = _context.AutorController.GetById(row.BrojLicneKarte);
            if (author == null)
            {
                AutoriGrid.Update();
                MessageBox.Show(this, "Izabrani autor više ne postoji.");
                return;
            }
            ShowAuthorDialog(author);
        }

        private void ShowAuthorDialog(Core.Models.Autor? author)
        {
            var dialog = new Views.Autor.AutorWindow(_context.AutorController, _context.AdresaController, author)
            {
                Owner = this
            };
            dialog.ShowDialog();
        }

        private void EntityTabs_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (e.OriginalSource != EntityTabs) return;

            if (e.RemovedItems.Contains(AutoriTab))
                AutoriGrid.UnselectAll();
            if (e.RemovedItems.Contains(KnjigeTab))
                KnjigeGrid.UnselectAll();

            UpdateActiveTabStatus();
        }

        private void UpdateActiveTabStatus()
        {
            if (EntityTabs.SelectedItem is TabItem tab &&
                MainStatusBar.Items.Count > 2 &&
                MainStatusBar.Items[2] is StatusBarItem statusItem)
            {
                statusItem.Content = tab.Header;
            }
        }

        private void Search_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (EntityTabs.SelectedContent is not DataGrid grid ||
                !grid.Items.CanFilter)
            {
                return;
            }

            string query = (e.Parameter as string)?.Trim() ?? string.Empty;

            var columns = grid.Columns
                .OfType<DataGridBoundColumn>()
                .Where(column => column.Visibility == Visibility.Visible)
                .ToArray();

            grid.Items.Filter = query.Length == 0
                ? null
                : item => columns.Any(column =>
                    column.OnCopyingCellClipboardContent(item)?
                        .ToString()?
                        .Contains(
                            query,
                            StringComparison.CurrentCultureIgnoreCase) == true);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Informacioni sistem uprave sajma knjiga\n" +
                "Verzija 1.0\n\n" +
                "Autori:\n" +
                "Mihajlo Cvejić\n" +
                "Luka Gligorić",
                "About",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            _context.SaveAll();
            MessageBox.Show("Podaci su uspešno sačuvani.");
        }

        private void UpdateDateTime()
        {
            DateTime now = DateTime.Now;
            DateStatus.Content = now.ToString("dd.MM.yyyy.");
            TimeStatus.Content = now.ToString("HH:mm:ss");
        }

        private void AddVisitor_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (EntityTabs.SelectedItem != PosetiociTab)
                return;

            var dialog = new WpfClient.Views.Posetilac.PosetilacDialog(
                _context.PosetilacController,
                _context.AdresaController)
            {
                Owner = this
            };

            dialog.ShowDialog();
        }

        private void EditVisitor_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (EntityTabs.SelectedItem != PosetiociTab)
                return;

            if (PosetiociGrid.SelectedItem is not PosetilacDTO selected)
            {
                MessageBox.Show("Prvo izaberi posetioca za izmenu.");
                return;
            }

            var posetilac = _context.PosetilacController
                .GetById(selected.BrojClanskeKarte);

            if (posetilac == null)
                return;

            var dialog = new WpfClient.Views.Posetilac.PosetilacDialog(
                _context.PosetilacController,
                _context.AdresaController,
                posetilac)
            {
                Owner = this
            };

            dialog.ShowDialog();
        }
    }
}
