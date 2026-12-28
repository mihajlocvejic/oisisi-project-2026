using Core.DAO;
using Core.Models;
using Core.Utils;
using Core.Validation;

namespace Core.Services
{
    public class AutorKnjigaService
    {
        private readonly AutorDAO _autorDAO;
        private readonly KnjigaDAO _knjigaDAO;
        private readonly AutorKnjigaDAO _autorKnjigaDAO;

        public AutorKnjigaService(AutorDAO autorDAO, KnjigaDAO knjigaDAO, AutorKnjigaDAO autorKnjigaDAO)
        {
            ArgumentNullException.ThrowIfNull(autorDAO);
            ArgumentNullException.ThrowIfNull(knjigaDAO);
            ArgumentNullException.ThrowIfNull(autorKnjigaDAO);
            _autorDAO = autorDAO;
            _knjigaDAO = knjigaDAO;
            _autorKnjigaDAO = autorKnjigaDAO;
        }

        public bool AutorPostoji(string brojLicneKarte) =>
            AutorValidator.IsValidIdentityCard(brojLicneKarte) && _autorDAO.GetById(brojLicneKarte) != null;

        public void DodajAutoraNaKnjigu(string brojLicneKarte, string isbn)
        {
            AutorKnjigaValidator.Validate(new AutorKnjiga(brojLicneKarte, isbn));
            Autor autor = _autorDAO.GetById(brojLicneKarte)
                ?? throw new InvalidOperationException("Autor ne postoji.");
            Knjiga knjiga = _knjigaDAO.GetByISBN(isbn)
                ?? throw new InvalidOperationException("Knjiga ne postoji.");
            if (_autorKnjigaDAO.Exists(autor.BrojLicneKarte, knjiga.ISBN))
                throw new InvalidOperationException("Autor je vec povezan sa ovom knjigom.");
            _autorKnjigaDAO.Add(autor.BrojLicneKarte, knjiga.ISBN);
        }

        internal void StageUnlink(Storage.CsvBatch batch, string brojLicneKarte, string isbn)
        {
            AutorKnjigaValidator.Validate(new AutorKnjiga(brojLicneKarte, isbn));
            Knjiga knjiga = _knjigaDAO.GetByISBN(isbn)
                ?? throw new InvalidOperationException("Knjiga ne postoji.");
            if (!_autorKnjigaDAO.Exists(brojLicneKarte, knjiga.ISBN))
                throw new InvalidOperationException("Veza autora i knjige ne postoji.");
            // Knjiga moze ostati bez autora.
            _autorKnjigaDAO.StageRemoval(batch, v => EntityComparison.SameISBN(v.ISBN, knjiga.ISBN)
                && EntityComparison.SameIdentifier(v.BrojLicneKarte, brojLicneKarte));
        }

        public List<string> GetAutoriZaKnjigu(string isbn) => _autorKnjigaDAO.GetAutoriZaKnjigu(isbn);
        public List<string> GetKnjigeZaAutora(string brojLicneKarte) => _autorKnjigaDAO.GetKnjigeZaAutora(brojLicneKarte);

        public void DodajKnjigu(Knjiga knjiga, List<string> brojeviLicnihKarata)
        {
            ArgumentNullException.ThrowIfNull(knjiga);
            ArgumentNullException.ThrowIfNull(brojeviLicnihKarata);
            KnjigaValidator.Validate(knjiga);
            if (brojeviLicnihKarata.Any(id => !AutorValidator.IsValidIdentityCard(id)))
                throw new ArgumentException("Broj licne karte autora nije ispravan.");

            // Svi autori se pronalaze pre upisa; u veze ulaze njihovi sacuvani identifikatori.
            List<Autor> autori = brojeviLicnihKarata.DistinctBy(EntityComparison.IdentifierKey)
                .Select(id => _autorDAO.GetById(id)
                    ?? throw new InvalidOperationException($"Autor sa licnom kartom {id} ne postoji."))
                .ToList();

            // Prazna lista autora je dozvoljena.
            _knjigaDAO.Add(knjiga);
            List<Action> undo = new() { () => _knjigaDAO.Remove(knjiga.ISBN) };
            try
            {
                foreach (Autor autor in autori)
                {
                    _autorKnjigaDAO.Add(autor.BrojLicneKarte, knjiga.ISBN);
                    undo.Add(() => _autorKnjigaDAO.Remove(autor.BrojLicneKarte, knjiga.ISBN));
                }
            }
            catch (Exception original)
            {
                Rollback(original, undo);
                throw;
            }
        }

        internal void StageBookRemoval(Storage.CsvBatch batch, Knjiga book)
        {
            _autorKnjigaDAO.StageRemoval(batch, v => EntityComparison.SameISBN(v.ISBN, book.ISBN));
            _knjigaDAO.StageRemoval(batch, book);
        }

        public List<Autor> GetAutoriKnjige(string isbn)
        {
            List<Autor> autori = new();
            foreach (string id in _autorKnjigaDAO.GetAutoriZaKnjigu(isbn))
            {
                Autor? autor = _autorDAO.GetById(id);
                if (autor != null) autori.Add(autor);
            }
            return autori;
        }

        internal void StageAuthorRemoval(Storage.CsvBatch batch, Autor author)
        {
            _autorKnjigaDAO.StageRemoval(batch, v =>
                EntityComparison.SameIdentifier(v.BrojLicneKarte, author.BrojLicneKarte));
            _autorDAO.StageRemoval(batch, author);
        }

        private static void Rollback(Exception original, List<Action> undo)
        {
            List<Exception> errors = new();
            // Svaki uspesan korak ima svoju suprotnu operaciju; pokusavamo sve obrnutim redom.
            for (int i = undo.Count - 1; i >= 0; i--)
            {
                try { undo[i](); }
                catch (Exception rollbackError) { errors.Add(rollbackError); }
            }
            // Zadrzavamo originalni izuzetak i njegov stack trace; oporavak nije transakcija.
            if (errors.Count > 0) original.Data["AutorKnjigaRollbackErrors"] = errors.ToArray();
        }
    }
}
