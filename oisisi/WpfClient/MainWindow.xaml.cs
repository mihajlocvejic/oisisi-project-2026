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
        public static readonly RoutedUICommand AuthorVisitorsCommand = new("Posetioci autora", nameof(AuthorVisitorsCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenVisitorsCommand = new("Posetioci", nameof(OpenVisitorsCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenBooksCommand = new("Knjige", nameof(OpenBooksCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenAuthorsCommand = new("Autori", nameof(OpenAuthorsCommand), typeof(MainWindow));
        public static readonly RoutedUICommand OpenPublishersCommand = new("Izdavaci", nameof(OpenPublishersCommand), typeof(MainWindow));
        public static readonly RoutedUICommand CompareVisitorsCommand = new("Poredjenje posetilaca", nameof(CompareVisitorsCommand), typeof(MainWindow));
        private readonly ApplicationContext _context;
        private readonly DispatcherTimer _timer = new();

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
            UpdateActiveTabStatus();
        }

        private void UpdateLanguage()
        {
            SerbianLanguageMenu.IsChecked = L.Language == "sr";
            EnglishLanguageMenu.IsChecked = L.Language == "en";
            AuthorVisitorsCommand.Text = L.Get("AuthorVisitors");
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
                    L.Get("AuthorsRemain"),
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
            string query = (e.Parameter as string)?.Trim() ?? string.Empty;
            if (PosetiociTab.IsSelected)
            {
                PosetiociGrid.ApplySearch(query);
                return;
            }

            if (EntityTabs.SelectedContent is not DataGrid grid ||
                !grid.Items.CanFilter)
                return;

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

        private void PreviousVisitorPage_Click(object sender, RoutedEventArgs e) =>
            PosetiociGrid.PreviousPage();

        private void NextVisitorPage_Click(object sender, RoutedEventArgs e) =>
            PosetiociGrid.NextPage();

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
