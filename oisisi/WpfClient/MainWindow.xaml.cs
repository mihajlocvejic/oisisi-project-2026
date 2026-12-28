using WpfClient.Localization;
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
        public static readonly RoutedUICommand SwitchSerbianCommand = new("Srpski", nameof(SwitchSerbianCommand), typeof(MainWindow));
        public static readonly RoutedUICommand SwitchEnglishCommand = new("English", nameof(SwitchEnglishCommand), typeof(MainWindow));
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
            UpdateLanguage();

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

        private void SerbianLanguage_Click(object sender, RoutedEventArgs e) => ChangeLanguage("sr");
        private void EnglishLanguage_Click(object sender, RoutedEventArgs e) => ChangeLanguage("en");

        private void ChangeLanguage(string language)
        {
            L.SetLanguage(language);
            UpdateLanguage();
            PosetiociGrid.RefreshPageLabel();
            AutoriGrid.Pages.RefreshPageLabel();
            KnjigeGrid.Pages.RefreshPageLabel();
            UpdateActiveTabStatus();
            UpdateDateTime();
        }

        private void UpdateLanguage()
        {
            Language = L.DateLanguage;
            SerbianLanguageMenu.IsChecked = L.Language == "sr";
            EnglishLanguageMenu.IsChecked = L.Language == "en";
            AuthorVisitorsCommand.Text = L.Get("AuthorVisitors");
            VisitorAuthorsCommand.Text = L.Get("VisitorAuthors");
            OpenVisitorsCommand.Text = L.Get("Visitors");
            OpenBooksCommand.Text = L.Get("Books");
            OpenAuthorsCommand.Text = L.Get("Authors");
            OpenPublishersCommand.Text = L.Get("Publishers");
            CompareVisitorsCommand.Text = L.Get("CompareVisitorsCommand");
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
                    L.Get("DeleteVisitor"),
                    L.Get("DeleteVisitorQuestion", visitor.Ime, visitor.Prezime) +
                    L.Get("VisitorCardQuestion", visitor.BrojClanskeKarte) +
                    L.Get("RelatedPurchases"),
                    () => _context.PosetilacController.Remove(
                        visitor.BrojClanskeKarte),
                    PosetiociGrid.Update);
            }
            else if (KnjigeTab.IsSelected &&
                     KnjigeGrid.SelectedItem is KnjigaDTO book)
            {
                ConfirmDelete(
                    L.Get("DeleteBook"),
                    L.Get("DeleteBookQuestion", book.Naziv) +
                    L.Get("BookIsbnQuestion", book.ISBN) +
                    L.Get("BookRelations") +
                    L.Get("AuthorsRemain") + (_context.KnjigaController.RemovesChief(book.ISBN)
                        ? "\n\n" + L.Get("ChiefRemovalWarning") : string.Empty),
                    () => _context.KnjigaController.Remove(book.ISBN),
                    KnjigeGrid.Update);
            }
            else if (AutoriTab.IsSelected &&
                     AutoriGrid.SelectedItem is AutorDTO author)
            {
                ConfirmDelete(
                    L.Get("DeleteAuthor"),
                    L.Get("DeleteAuthorQuestion", author.Ime, author.Prezime) +
                    L.Get("AuthorIdQuestion", author.BrojLicneKarte) +
                    L.Get("AuthorRelations"),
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
            if (LocalizedMessageBox.Show(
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
                    LocalizedMessageBox.Show(
                        this,
                        L.Get("DeleteFailed"),
                        title,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex) when (
                ex is IOException or UnauthorizedAccessException)
            {
                LocalizedMessageBox.Show(
                    this,
                    L.Get("SavePartial1") +
                    L.Get("SavePartial2"),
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
                EntityTools.SearchBox.SetResourceReference(FrameworkElement.ToolTipProperty,
                    active == AutoriTab ? "SearchAuthorsHint"
                    : active == KnjigeTab ? "SearchBooksHint"
                    : "SearchVisitorsHint");
            }
            UpdateActiveTabStatus();
        }

        private void UpdateActiveTabStatus()
        {
            if (EntityTabs.SelectedItem is TabItem tab &&
                MainStatusBar.Items.Count > 2 &&
                MainStatusBar.Items[2] is StatusBarItem statusItem)
            {
                statusItem.SetBinding(ContentControl.ContentProperty,
                    new System.Windows.Data.Binding(nameof(TabItem.Header)) { Source = tab });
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
            LocalizedMessageBox.Show(
                this,
                L.Get("AboutText"),
                L.Get("AboutTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (TrySaveAll())
                LocalizedMessageBox.Show(this, L.Get("Saved"));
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
                LocalizedMessageBox.Show(this,
                    L.Get("SaveFailed"),
                    L.Get("SaveError"), MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void UpdateDateTime()
        {
            DateTime now = DateTime.Now;
            DateStatus.Content = now.ToString("d", L.DisplayCulture);
            TimeStatus.Content = now.ToString("HH:mm:ss", L.DisplayCulture);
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
