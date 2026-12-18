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
