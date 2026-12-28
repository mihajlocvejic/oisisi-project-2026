using Core.DAO;
using Core.Models;
using Core.Services;
using Core.Utils;
using Core.Validation;
using Core.Observer;

namespace Core.Controllers
{
    public class KnjigaController
    {
        private readonly KnjigaDAO _dao;
        private readonly AutorKnjigaService _service;
        private readonly IzdavacDAO _izdavacDAO;
        private readonly KupovinaDAO _kupovinaDAO;
        private readonly PosetilacDAO _posetilacDAO;

        public KnjigaController(
            KnjigaDAO dao,
            AutorKnjigaService service,
            KupovinaDAO kupovinaDAO,
            PosetilacDAO posetilacDAO,
            IzdavacDAO izdavacDAO)
        {
            ArgumentNullException.ThrowIfNull(dao);
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(kupovinaDAO);
            ArgumentNullException.ThrowIfNull(posetilacDAO);
            ArgumentNullException.ThrowIfNull(izdavacDAO);

            _dao = dao;
            _service = service;
            _kupovinaDAO = kupovinaDAO;
            _posetilacDAO = posetilacDAO;
            _izdavacDAO = izdavacDAO;
        }

        public bool Add(Knjiga? knjiga, List<string>? brojeviLicnihKarata)
        {
            if (!KnjigaValidator.IsValid(knjiga)
                || brojeviLicnihKarata == null
                || brojeviLicnihKarata.Any(id =>
                    !AutorValidator.IsValidIdentityCard(id)))
                return false;

            if (_izdavacDAO.GetById(knjiga!.SifraIzdavaca) == null)
                return false;

            try
            {
                _service.DodajKnjigu(knjiga!, brojeviLicnihKarata);
                RefreshPublisherBooks();
                return true;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        public bool Update(string isbn, Knjiga? knjiga)
        {
            if (!KnjigaValidator.IsValidISBN(isbn)
                || !KnjigaValidator.IsValid(knjiga)
                || !EntityComparison.SameISBN(isbn, knjiga!.ISBN)
                || _dao.GetByISBN(isbn) is not Knjiga original)
                return false;

            if (_izdavacDAO.GetById(knjiga!.SifraIzdavaca) == null)
                return false;

            try
            {
                using var batch = new Storage.CsvBatch();
                if (original.Cena != knjiga.Cena)
                    _kupovinaDAO.StageLegacyPrices(batch, original);
                _dao.StageUpdate(batch, knjiga);
                StageChiefChange(batch, isbn, newPublisher: knjiga.SifraIzdavaca);
                batch.Commit();
                RefreshPublisherBooks();
                _dao.KnjigaSubject.NotifyObservers();
                return true;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        public bool Remove(string isbn)
        {
            if (!KnjigaValidator.IsValidISBN(isbn) || _dao.GetByISBN(isbn) is not Knjiga knjiga)
                return false;

            using var batch = new Storage.CsvBatch();
            _service.StageBookRemoval(batch, knjiga);
            _kupovinaDAO.StageRemoval(batch, k => EntityComparison.SameISBN(k.ISBN, isbn));
            _posetilacDAO.StageBookRemoval(batch, isbn);
            StageChiefChange(batch, isbn);
            batch.Commit();
            RefreshPublisherBooks();
            _dao.KnjigaSubject.NotifyObservers();
            _posetilacDAO.PosetilacSubject.NotifyObservers();
            return true;
        }

        public Knjiga? GetByISBN(string isbn) => _dao.GetByISBN(isbn);
        public void Subscribe(IObserver observer) => _dao.KnjigaSubject.Subscribe(observer);

        public void Unsubscribe(IObserver observer) => _dao.KnjigaSubject.Unsubscribe(observer);

        public List<Knjiga> GetAll() => _dao.GetAll();
        public List<Knjiga> GetKnjigeAutora(string brojLicneKarte)
        {
            if (!AutorPostoji(brojLicneKarte)) return new List<Knjiga>();
            var isbns = _service.GetKnjigeZaAutora(brojLicneKarte);
            return _dao.GetAll().Where(k => isbns.Any(isbn => EntityComparison.SameISBN(k.ISBN, isbn))).ToList();
        }

        public List<Knjiga> GetDostupneKnjigeAutoru(string brojLicneKarte)
        {
            if (!AutorPostoji(brojLicneKarte)) return new List<Knjiga>();
            var isbns = _service.GetKnjigeZaAutora(brojLicneKarte);
            return _dao.GetAll().Where(k => !isbns.Any(isbn => EntityComparison.SameISBN(k.ISBN, isbn))).ToList();
        }

        public List<Autor> GetAutoriSaListeZelja(string brojClanskeKarte)
        {
            var posetilac = _posetilacDAO.GetById(brojClanskeKarte);
            if (posetilac == null)
                return new();

            return posetilac.ListaZeljaISBN
                .SelectMany(_service.GetAutoriKnjige)
                .DistinctBy(a => EntityComparison.IdentifierKey(a.BrojLicneKarte))
                .OrderBy(a => a.Prezime)
                .ThenBy(a => a.Ime)
                .ToList();
        }

        public List<Autor> GetAutoriKnjige(string isbn) => _service.GetAutoriKnjige(isbn);
        public List<string> GetAutoriZaKnjigu(string isbn) => _service.GetAutoriZaKnjigu(isbn);
        public bool AutorPostoji(string id) => AutorValidator.IsValidIdentityCard(id) && _service.AutorPostoji(id);

        public bool UkloniAutoraSaKnjige(string brojLicneKarte, string isbn)
        {
            if (!AutorValidator.IsValidIdentityCard(brojLicneKarte) || !KnjigaValidator.IsValidISBN(isbn)) return false;
            try
            {
                using var batch = new Storage.CsvBatch();
                _service.StageUnlink(batch, brojLicneKarte, isbn);
                StageChiefChange(batch, isbn, brojLicneKarte);
                batch.Commit();
                _dao.KnjigaSubject.NotifyObservers();
                return true;
            }
            catch (InvalidOperationException) { return false; }
        }

        public bool DodajAutoraNaKnjigu(string brojLicneKarte, string isbn)
        {
            if (!AutorValidator.IsValidIdentityCard(brojLicneKarte) || !KnjigaValidator.IsValidISBN(isbn)) return false;
            try
            {
                _service.DodajAutoraNaKnjigu(brojLicneKarte, isbn);
                _dao.KnjigaSubject.NotifyObservers();
                return true;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        // Brisanje, promena izdavača i uklanjanje autorstva mogu ukloniti poslednju vezu šefa.
        public bool RemovesChief(string isbn, string? authorId = null, string? newPublisher = null) =>
            PublisherLosingChief(isbn, authorId, newPublisher) != null;

        private Izdavac? PublisherLosingChief(string isbn, string? authorId, string? newPublisher)
        {
            var book = _dao.GetByISBN(isbn);
            if (book == null || (newPublisher != null &&
                EntityComparison.SameIdentifier(newPublisher, book.SifraIzdavaca))) return null;

            var publisher = _izdavacDAO.GetById(book.SifraIzdavaca);
            var chief = publisher?.SefIzdavaca;
            if (chief == null || (authorId != null &&
                !EntityComparison.SameIdentifier(authorId, chief.BrojLicneKarte))) return null;

            var books = GetKnjigeAutora(chief.BrojLicneKarte)
                .Where(k => EntityComparison.SameIdentifier(k.SifraIzdavaca, book.SifraIzdavaca)).ToList();
            return books.Count == 1 && EntityComparison.SameISBN(books[0].ISBN, isbn) ? publisher : null;
        }

        private void StageChiefChange(Storage.CsvBatch batch, string isbn, string? authorId = null,
            string? newPublisher = null)
        {
            var publisher = PublisherLosingChief(isbn, authorId, newPublisher);
            if (publisher != null)
                _izdavacDAO.StageChiefRemoval(batch, publisher);
        }

        private void RefreshPublisherBooks()
        {
            foreach (Izdavac izdavac in _izdavacDAO.GetAll())
            {
                izdavac.Knjige = _dao.GetAll()
                    .Where(k => EntityComparison.SameIdentifier(
                        k.SifraIzdavaca, izdavac.Sifra))
                    .ToList();
            }
        }
    }
}
