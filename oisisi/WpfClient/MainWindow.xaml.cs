using Core;
using System;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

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

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchActiveGrid();
        }

        private void SearchTextBox_KeyDown(
            object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
                SearchActiveGrid();
        }

        private void SearchActiveGrid()
        {
            DataGrid grid = EntityTabs.SelectedIndex switch
            {
                0 => PosetiociGrid,
                1 => AutoriGrid,
                2 => KnjigeGrid,
                _ => null
            };

            if (grid == null)
                return;

            string query = SearchTextBox.Text.Trim();

            grid.Items.Filter = string.IsNullOrWhiteSpace(query)
                ? null
                : item => item != null &&
                    item.GetType()
                        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        .Where(property => property.CanRead)
                        .Any(property =>
                        {
                            try
                            {
                                return property.GetValue(item)?.ToString()
                                    ?.Contains(
                                        query,
                                        StringComparison.OrdinalIgnoreCase) == true;
                            }
                            catch
                            {
                                return false;
                            }
                        });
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