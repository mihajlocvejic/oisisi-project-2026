using Core;
using System;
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

        private void EntityTabs_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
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