using Core;
using System.Data;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WpfClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ApplicationContext _context;
        private readonly DispatcherTimer _timer = new();

        public MainWindow()
        {
            InitializeComponent();
            _context = new ApplicationContext();

            PosetiociPanel.Refresh(_context.PosetilacController);

            UpdateDateTime();

            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (sender, e) => UpdateDateTime();
            _timer.Start();

            Closed += (sender, e) => _timer.Stop();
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