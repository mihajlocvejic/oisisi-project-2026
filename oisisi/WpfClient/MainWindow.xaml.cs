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
            e.CanExecute = AutoriTab?.IsSelected == true
                || PosetiociTab?.IsSelected == true;
        }

        private void New_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (PosetiociTab.IsSelected)
            {
                ShowVisitorDialog(null);
                return;
            }

            if (AutoriTab.IsSelected)
                ShowAuthorDialog(null);
        }

        private void Delete_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = AutoriTab?.IsSelected == true
                && AutoriGrid.SelectedItem is DTO.AutorDTO;
        }

        private void Delete_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (!AutoriTab.IsSelected ||
                AutoriGrid.SelectedItem is not DTO.AutorDTO row)
            {
                return;
            }

            const string title = "Brisanje autora";
            string question =
                $"Da li želite da obrišete autora {row.Ime} {row.Prezime} " +
                $"(broj lične karte: {row.BrojLicneKarte})?\n\n" +
                "Veze sa knjigama i izdavačima biće uklonjene. Knjige ostaju u sistemu.";

            if (MessageBox.Show(
                    this,
                    question,
                    title,
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                if (!_context.AutorController.Remove(row.BrojLicneKarte))
                {
                    AutoriGrid.Update();
                    MessageBox.Show(
                        this,
                        "Autor nije obrisan. Proverite izabrani red.",
                        title,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex) when (
                ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(
                    this,
                    "Nisu sačuvane sve izmene. Proverite pristup CSV datotekama " +
                    "i stanje autora i izdavača.",
                    title,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Edit_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute =
                (AutoriTab?.IsSelected == true &&
                 AutoriGrid.SelectedItem is DTO.AutorDTO)
                ||
                (PosetiociTab?.IsSelected == true &&
                 PosetiociGrid.SelectedItem is PosetilacDTO);
        }

        private void Edit_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (PosetiociTab.IsSelected &&
                PosetiociGrid.SelectedItem is PosetilacDTO visitorRow)
            {
                var visitor = _context.PosetilacController
                    .GetById(visitorRow.BrojClanskeKarte);

                if (visitor != null)
                    ShowVisitorDialog(visitor);

                return;
            }

            if (AutoriTab.IsSelected &&
                AutoriGrid.SelectedItem is DTO.AutorDTO authorRow)
            {
                var author = _context.AutorController
                    .GetById(authorRow.BrojLicneKarte);

                if (author == null)
                {
                    AutoriGrid.Update();
                    MessageBox.Show(this, "Izabrani autor više ne postoji.");
                    return;
                }

                ShowAuthorDialog(author);
            }
        }

        private void ShowAuthorDialog(Core.Models.Autor? author)
        {
            var dialog = new Views.Autor.AutorWindow(
                _context.AutorController,
                _context.AdresaController,
                author)
            {
                Owner = this
            };

            dialog.ShowDialog();
        }

        private void ShowVisitorDialog(Core.Models.Posetilac? visitor)
        {
            var dialog = new Views.Posetilac.PosetilacDialog(
                _context.PosetilacController,
                _context.AdresaController,
                visitor)
            {
                Owner = this
            };

            dialog.ShowDialog();
        }

        private void EntityTabs_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (e.OriginalSource != EntityTabs)
                return;

            if (e.RemovedItems.Contains(AutoriTab))
                AutoriGrid.UnselectAll();

            if (e.RemovedItems.Contains(KnjigeTab))
                KnjigeGrid.UnselectAll();

            if (e.RemovedItems.Contains(PosetiociTab))
                PosetiociGrid.UnselectAll();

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
    }
}