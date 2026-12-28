using Core;
using System;
using System.ComponentModel;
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
        public static readonly RoutedUICommand VisitorAuthorsCommand = new("Autori sa liste želja", nameof(VisitorAuthorsCommand), typeof(MainWindow));
        public static readonly RoutedUICommand AuthorVisitorsCommand = new("Posetioci autora", nameof(AuthorVisitorsCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenVisitorsCommand = new("Posetioci", nameof(OpenVisitorsCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenBooksCommand = new("Knjige", nameof(OpenBooksCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenAuthorsCommand = new("Autori", nameof(OpenAuthorsCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenPublishersCommand = new("Izdavaci", nameof(OpenPublishersCommand), typeof(MainWindow));
        public static readonly RoutedUICommand CompareVisitorsCommand = new("Poredjenje posetilaca", nameof(CompareVisitorsCommand), typeof(MainWindow));
        private readonly ApplicationContext _context;
        private readonly DispatcherTimer _timer = new();
        private readonly Dictionary<TabItem, string> _searchQueries = new();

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
                || PosetiociTab?.IsSelected == true
                || KnjigeTab?.IsSelected == true;
        }

        private void New_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (PosetiociTab.IsSelected)
            {
                ShowVisitorDialog(null);
                return;
            }

            if (AutoriTab.IsSelected)
            {
                ShowAuthorDialog(null);
                return;
            }

            if (KnjigeTab.IsSelected)
                ShowBookDialog(null);
        }

        private void Delete_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute =
                (PosetiociTab?.IsSelected == true &&
                 PosetiociGrid.SelectedItem is PosetilacDTO)
                ||
                (AutoriTab?.IsSelected == true &&
                 AutoriGrid.SelectedItem is AutorDTO)
                ||
                (KnjigeTab?.IsSelected == true &&
                 KnjigeGrid.SelectedItem is KnjigaDTO);
        }

        private void Delete_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (PosetiociTab.IsSelected &&
                PosetiociGrid.SelectedItem is PosetilacDTO visitor)
            {
                ConfirmDelete(
                    "Brisanje posetioca",
                    $"Da li želite da obrišete posetioca {visitor.Ime} {visitor.Prezime} " +
                    $"(broj članske karte: {visitor.BrojClanskeKarte})?\n\n" +
                    "Povezane kupovine biće uklonjene.",
                    () => _context.PosetilacController.Remove(
                        visitor.BrojClanskeKarte),
                    PosetiociGrid.Update);
            }
            else if (KnjigeTab.IsSelected &&
                     KnjigeGrid.SelectedItem is KnjigaDTO book)
            {
                ConfirmDelete(
                    "Brisanje knjige",
                    $"Da li želite da obrišete knjigu „{book.Naziv}“ " +
                    $"(ISBN: {book.ISBN})?\n\n" +
                    "Biće uklonjene i kupovine, unosi na listama želja i veze sa autorima. " +
                    "Autori ostaju u sistemu.",
                    () => _context.KnjigaController.Remove(book.ISBN),
                    KnjigeGrid.Update);
            }
            else if (AutoriTab.IsSelected &&
                     AutoriGrid.SelectedItem is AutorDTO author)
            {
                ConfirmDelete(
                    "Brisanje autora",
                    $"Da li želite da obrišete autora {author.Ime} {author.Prezime} " +
                    $"(broj lične karte: {author.BrojLicneKarte})?\n\n" +
                    "Veze sa knjigama i izdavačima biće uklonjene. Knjige ostaju u sistemu.",
                    () => _context.AutorController.Remove(author.BrojLicneKarte),
                    AutoriGrid.Update);
            }
        }

        private void ConfirmDelete(
            string title,
            string question,
            Func<bool> remove,
            Action refresh)
        {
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
                if (!remove())
                {
                    refresh();
                    MessageBox.Show(
                        this,
                        "Brisanje nije završeno. Proverite izabrani red.",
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
                    "i stanje povezanih podataka.",
                    title,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Edit_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute =
                (AutoriTab?.IsSelected == true &&
                 AutoriGrid.SelectedItem is AutorDTO)
                ||
                (PosetiociTab?.IsSelected == true &&
                 PosetiociGrid.SelectedItem is PosetilacDTO)
                ||
                (KnjigeTab?.IsSelected == true &&
                 KnjigeGrid.SelectedItem is KnjigaDTO);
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
                AutoriGrid.SelectedItem is AutorDTO authorRow)
            {
                var author = _context.AutorController
                    .GetById(authorRow.BrojLicneKarte);

                if (author != null)
                    ShowAuthorDialog(author);

                return;
            }

            if (KnjigeTab.IsSelected &&
                KnjigeGrid.SelectedItem is KnjigaDTO bookRow)
            {
                var book = _context.KnjigaController.GetByISBN(bookRow.ISBN);

                if (book != null)
                    ShowBookDialog(book);
            }
        }

        private void ShowAuthorDialog(Core.Models.Autor? author)
        {
            var dialog = new Views.Autor.AutorWindow(
                _context.AutorController,
                _context.AdresaController,
                _context.KnjigaController,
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
                _context.KnjigaController,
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

            if (EntityTabs.SelectedItem is TabItem active)
            {
                EntityTools.SearchBox.Text = _searchQueries.GetValueOrDefault(active, string.Empty);
                EntityTools.SearchBox.ToolTip = active == AutoriTab ? "Prezime ili prezime, ime"
                    : active == KnjigeTab ? "Deo naziva ili ISBN broja"
                    : "Prezime | Prezime, ime | Broj kartice, ime, prezime";
            }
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
            if (EntityTabs.SelectedItem is not TabItem active)
                return;

            string query = (e.Parameter as string ?? EntityTools.SearchBox.Text).Trim();
            _searchQueries[active] = query;
            if (active == PosetiociTab)
                PosetiociGrid.ApplySearch(query);
            else if (active == AutoriTab)
                AutoriGrid.ApplySearch(query);
            else if (active == KnjigeTab)
                KnjigeGrid.ApplySearch(query);
        }

        private void PreviousVisitorPage_Click(object sender, RoutedEventArgs e) =>
            PosetiociGrid.PreviousPage();

        private void NextVisitorPage_Click(object sender, RoutedEventArgs e) =>
            PosetiociGrid.NextPage();

        private void PreviousAuthorPage_Click(object sender, RoutedEventArgs e) =>
            AutoriGrid.Pages.PreviousPage();

        private void NextAuthorPage_Click(object sender, RoutedEventArgs e) =>
            AutoriGrid.Pages.NextPage();

        private void PreviousBookPage_Click(object sender, RoutedEventArgs e) =>
            KnjigeGrid.Pages.PreviousPage();

        private void NextBookPage_Click(object sender, RoutedEventArgs e) =>
            KnjigeGrid.Pages.NextPage();

        private void OpenVisitors_Click(object sender, RoutedEventArgs e)
        {
            EntityTabs.SelectedItem = PosetiociTab;
        }

        private void OpenBooks_Click(object sender, RoutedEventArgs e)
        {
            EntityTabs.SelectedItem = KnjigeTab;
        }

        private void OpenAuthors_Click(object sender, RoutedEventArgs e)
        {
            EntityTabs.SelectedItem = AutoriTab;
        }

        private void VisitorAuthors_CanExecute(object sender, CanExecuteRoutedEventArgs e) =>
            e.CanExecute = PosetiociTab?.IsSelected == true && PosetiociGrid.SelectedItem is PosetilacDTO;

        private void VisitorAuthors_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (!PosetiociTab.IsSelected || PosetiociGrid.SelectedItem is not PosetilacDTO visitor)
                return;

            var authors = _context.KnjigaController.GetAutoriSaListeZelja(visitor.BrojClanskeKarte)
                .Select(a => new AutorDTO(a)).ToList();
            var dialog = new Views.Autor.PosetilacAutoriWindow(visitor, authors) { Owner = this };
            dialog.ShowDialog();
        }

        private void AuthorVisitors_CanExecute(object sender, CanExecuteRoutedEventArgs e) =>
            e.CanExecute = AutoriTab?.IsSelected == true && AutoriGrid.SelectedItem is AutorDTO;

        private void AuthorVisitors_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            if (AutoriTab.IsSelected && AutoriGrid.SelectedItem is AutorDTO autor)
            {
                var isbns = _context.KnjigaController.GetKnjigeAutora(autor.BrojLicneKarte).Select(k => k.ISBN);
                var posetioci = _context.PosetilacController.GetPosetiociSaZeljama(isbns);
                var dialog = new Views.Posetilac.AutorPosetiociWindow(autor, posetioci) { Owner = this };
                dialog.ShowDialog();
            }
        }

        private void CompareVisitors_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Views.Posetilac.PoredjenjePosetilacaWindow(_context.PosetilacController, _context.KnjigaController)
                { Owner = this };
            dialog.ShowDialog();
        }

        private void OpenPublishers_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Views.Izdavac.IzdavacWindow(_context.IzdavacController)
            {
                Owner = this
            };

            dialog.ShowDialog();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                this,
                "Informacioni sistem uprave sajma knjiga\n" +
                "Verzija 1.0\n\n" +
                "Aplikacija namenjena referentima sajma knjiga za upravljanje " +
                "posetiocima, autorima, knjigama i izdavačima.\n\n" +
                "Autori:\n\n" +
                "Mihajlo Cvejić – student treće godine Računarstva i automatike " +
                "na Fakultetu tehničkih nauka u Novom Sadu. U projektu radi na " +
                "posetiocima, kupovinama, izdavačima i zajedničkoj serijalizaciji.\n\n" +
                "Luka Gligorić – student Fakulteta tehničkih nauka u Novom Sadu. " +
                "U projektu radi na autorima, knjigama, adresama i vezama autora i knjiga.",
                "About",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (TrySaveAll())
                MessageBox.Show(this, "Podaci su uspešno sačuvani.");
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);

            if (!e.Cancel && !TrySaveAll())
                e.Cancel = true;
        }

        private bool TrySaveAll()
        {
            try
            {
                _context.SaveAll();
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this,
                    "Podaci nisu u potpunosti sacuvani. Proverite pristup CSV datotekama i pokusajte ponovo.",
                    "Greska pri cuvanju", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void UpdateDateTime()
        {
            DateTime now = DateTime.Now;
            DateStatus.Content = now.ToString("dd.MM.yyyy.");
            TimeStatus.Content = now.ToString("HH:mm:ss");
        }

        private void ShowBookDialog(Core.Models.Knjiga? book)
        {
            var dialog = new Views.Knjiga.KnjigaWindow(
                _context.KnjigaController,
                _context.IzdavacController,
                book)
            {
                Owner = this
            };

            dialog.ShowDialog();
        }
    }
}
