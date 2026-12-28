# OISISI Team Project 2026/2027

Book Fair Management System developed as part of the OISISI course at the Faculty of Technical Sciences, University of Novi Sad.

## Team Members

### Student 1 — Mihajlo Cvejic
- Visitor model, validation and CRUD operations
- Purchase model, validation and CRUD operations
- Publisher model, validation and CRUD operations
- Shared serialization and application initialization

### Student 2 — Luka Gligoric
- Author model, validation and CRUD operations
- Book model, validation and CRUD operations
- Address model, validation and CRUD operations
- Author-book relationship management

## Project Structure

- **Core** — Domain models, controllers, DAO classes, services, validation and CSV persistence.
- **ConsoleClient** — Console-based user interface.
- **WpfClient** - WPF graphical user interface for managing visitors, authors and books.

## First Checkpoint

- Entity creation, modification, deletion and display
- CSV serialization and deserialization
- Input validation
- Referential integrity and cascading deletion
- Shared backend initialization
- Successfully passed 34 automated backend tests

## Second Checkpoint (Sections 8.5-8.12)

### Student 1 - Mihajlo Cvejic
- 8.6 - Menu bar (entity navigation, publisher window, Save, Close and About)
- 8.8 - Status bar
- 8.9 - Visitor table
- 8.10 - Visitor and book creation
- 8.11 - Visitor editing, including the Information, Purchased Books and Wishlist tabs, and book editing
- 8.12 - Visitor deletion
- Saving application data on close

### Student 2 - Luka Gligoric
- 8.5 - Main window and entity tabs
- 8.7 - Toolbar and search controls
- 8.9 - Author and book tables
- 8.10 - Author creation
- 8.11 - Author editing
- 8.12 - Author and book deletion

Both students share the Core backend. The second checkpoint includes input validation, table refresh and referential integrity for the associated operations. Keyboard accelerators are outside the scope of this checkpoint.

## Final Checkpoint (Sections 8.13-8.32)

### Student 1 - Mihajlo Cvejic
- 8.6 - Menu bar keyboard accelerators
- 8.13-8.14 - Purchased books, average rating and total spending, purchase cancellation and wishlist transfer
- 8.16 - Add eligible books to a visitor's wishlist
- 8.19-8.20 - Visitor search, sorting and pagination (16 visitors per page)
- 8.21-8.23 - Display, add and remove books in the author editing dialog
- 8.26 - Assign a publisher chief from authors of published books with at least five years of experience
- 8.27 - Visitors with books by a selected author on their wishlist
- 8.29 - Compare visitors by two distinct books (both wished; bought first but not second)

### Student 2 - Luka Gligoric (allocated tasks)
- 8.7 - Toolbar keyboard accelerators
- 8.15, 8.17-8.18 - Wishlist display, wish removal and purchase registration
- 8.19-8.20 - Author and book search, sorting and pagination
- 8.24-8.25 - Add and remove authors from a book
- 8.28 - Authors of books on a selected visitor's wishlist
- 8.30-8.31 - Publisher books and authors

### Shared work
- 8.32 - Serbian and English localization for all currently merged WPF screens; extend translations to new screens before final submission.
- Final integrated testing after both students' branches are merged.

## Language

Use **Jezik / Language** on the menu bar to switch between Serbian (Latin) and English while the application is running. The selected tab, filter and selection are retained. User data and CSV formats are not translated.

- `WpfClient/Localization/Strings.sr.xaml` and `Strings.en.xaml` contain matching translation keys.
- Use `{DynamicResource Key}` for XAML labels, `{Binding [Key], Source={x:Static loc:L.Strings}}` for data grid column headers, and `L.Get("Key", arguments)` for programmatically displayed messages.
- Use `LocalizedMessageBox.Show` for application messages with translated buttons.

## Technologies

- C#
- .NET 10
- WPF
- CSV file storage
- MVC architecture
- Git and GitHub

## Getting Started

1. Clone the repository.
2. Open the solution in Visual Studio.
3. Set WpfClient as the startup project for the graphical application, or ConsoleClient for the console interface.
4. Build and run the application.

Publisher records must exist before creating books. They can be added through ConsoleClient if the CSV files are empty. Both clients use the CSV files in `oisisi/Core/Data`.
