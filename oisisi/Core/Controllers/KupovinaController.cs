using System.Collections.Generic;
using Core.DAO;
using Core.Models;
using Core.Validation;
using Core.Utils;
using System.Linq;

namespace Core.Controllers
{
    public class KupovinaController
    {
        private readonly KupovinaDAO _dao;
        private readonly PosetilacDAO _posetilacDAO;
        private readonly KnjigaDAO _knjigaDAO;

        public KupovinaController(
            KupovinaDAO dao,
            PosetilacDAO posetilacDAO,
            KnjigaDAO knjigaDAO)
        {
            _dao = dao;
            _posetilacDAO = posetilacDAO;
            _knjigaDAO = knjigaDAO;
        }

        public bool Add(Kupovina kupovina) => Add(kupovina, requireWishlist: false);

        internal bool AddFromWishlist(Kupovina kupovina) => Add(kupovina, requireWishlist: true);

        private bool Add(Kupovina kupovina, bool requireWishlist)
        {
            if (!KupovinaValidator.IsValid(kupovina))
                return false;

            var visitor = _posetilacDAO.GetById(kupovina.BrojClanskeKarte);
            var book = _knjigaDAO.GetByISBN(kupovina.ISBN);
            if (visitor == null || book == null ||
                (requireWishlist && !visitor.ListaZeljaISBN.Any(i => EntityComparison.SameISBN(i, book.ISBN))) ||
                HasPurchase(visitor.BrojClanskeKarte, book.ISBN))
                return false;

            var rows = _dao.GetAll();
            rows.Add(_dao.Create(new Kupovina(0, visitor.BrojClanskeKarte, book.ISBN,
                kupovina.DatumKupovine.Date, kupovina.Ocena, kupovina.Komentar, book.Cena)));
            Commit(rows, new[] { visitor });
            return true;
        }

        public bool Update(int id, Kupovina kupovina)
        {
            if (!KupovinaValidator.IsValid(kupovina) || kupovina.Id != id)
                return false;

            var original = _dao.GetById(id);
            if (original == null) return false;
            var oldVisitor = _posetilacDAO.GetById(original.BrojClanskeKarte);
            var visitor = _posetilacDAO.GetById(kupovina.BrojClanskeKarte);
            var oldBook = _knjigaDAO.GetByISBN(original.ISBN);
            var book = _knjigaDAO.GetByISBN(kupovina.ISBN);
            if (oldVisitor == null || visitor == null || oldBook == null || book == null ||
                HasPurchase(visitor.BrojClanskeKarte, book.ISBN, id))
                return false;

            // Changing the purchased book records the new book's current price.
            // Changing rating, date, comment or owner keeps the original price.
            decimal? price = EntityComparison.SameISBN(original.ISBN, book.ISBN)
                ? original.CenaPriKupovini : book.Cena;
            var rows = _dao.GetAll();
            rows[rows.IndexOf(original)] = new Kupovina(id, visitor.BrojClanskeKarte, book.ISBN,
                kupovina.DatumKupovine.Date, kupovina.Ocena, kupovina.Komentar, price);
            Commit(rows, new[] { oldVisitor, visitor });
            return true;
        }

        public bool Remove(int id) => Cancel(id, null);

        internal bool Cancel(int id, string? expectedCard)
        {
            var original = _dao.GetById(id);
            if (original == null ||
                (expectedCard != null && !EntityComparison.SameIdentifier(original.BrojClanskeKarte, expectedCard)))
                return false;
            var visitor = _posetilacDAO.GetById(original.BrojClanskeKarte);
            var book = _knjigaDAO.GetByISBN(original.ISBN);
            if (visitor == null || book == null) return false;

            var rows = _dao.GetAll().Where(k => k.Id != id).ToList();
            Commit(rows, new[] { visitor }, book.ISBN);
            return true;
        }

        private bool HasPurchase(string card, string isbn, int? exceptId = null) =>
            _dao.GetByPosetilac(card).Any(k => k.Id != exceptId && EntityComparison.SameISBN(k.ISBN, isbn));

        private void Commit(List<Kupovina> rows, IEnumerable<Posetilac> visitors, string? cancelledIsbn = null)
        {
            var changes = new Dictionary<Posetilac, (List<Kupovina> Kupovine, List<string> Zelje)>();
            foreach (var visitor in visitors.Distinct())
            {
                var purchases = rows.Where(k => EntityComparison.SameIdentifier(k.BrojClanskeKarte, visitor.BrojClanskeKarte)).ToList();
                var wishes = visitor.ListaZeljaISBN
                    .Where(isbn => !purchases.Any(k => EntityComparison.SameISBN(k.ISBN, isbn)))
                    .DistinctBy(isbn => EntityComparison.IdentifierKey(isbn.Replace("-", ""))).ToList();

                if (cancelledIsbn != null && !purchases.Any(k => EntityComparison.SameISBN(k.ISBN, cancelledIsbn)) &&
                    !wishes.Any(isbn => EntityComparison.SameISBN(isbn, cancelledIsbn)))
                    wishes.Add(cancelledIsbn);
                changes.Add(visitor, (purchases, wishes));
            }

            using var batch = new Storage.CsvBatch();
            _dao.StageSnapshot(batch, rows);
            _posetilacDAO.StagePurchaseChanges(batch, changes);
            try
            {
                batch.Commit();
            }
            catch (Exception error)
            {
                // CsvBatch reports any failed rollback using the affected path as a key.
                if (error.Data.Keys.Cast<object>().Any(k => k is string path && Path.IsPathFullyQualified(path)))
                    error.Data["RollbackError"] = true;
                throw;
            }

            var allVisitors = _posetilacDAO.GetAll();
            foreach (var book in _knjigaDAO.GetAll())
            {
                book.KupciClanskeKarte = rows.Where(k => EntityComparison.SameISBN(k.ISBN, book.ISBN))
                    .Select(k => k.BrojClanskeKarte).DistinctBy(EntityComparison.IdentifierKey).ToList();
                book.ListaZeljaClanskeKarte = allVisitors
                    .Where(p => p.ListaZeljaISBN.Any(isbn => EntityComparison.SameISBN(isbn, book.ISBN)))
                    .Select(p => p.BrojClanskeKarte).ToList();
            }
            _posetilacDAO.PosetilacSubject.NotifyObservers();
            _knjigaDAO.KnjigaSubject.NotifyObservers();
        }

        public List<Kupovina> GetAll()
        {
            return _dao.GetAll();
        }

        public Kupovina? GetById(int id)
        {
            return _dao.GetById(id);
        }

        public bool PosetilacExists(string brojClanskeKarte)
        {
            return _posetilacDAO.GetById(brojClanskeKarte) != null;
        }

        public bool KnjigaExists(string isbn)
        {
            return _knjigaDAO.GetByISBN(isbn) != null;
        }

        public bool CanAddPurchase()
        {
            return _posetilacDAO.GetAll().Count > 0
                && _knjigaDAO.GetAll().Count > 0;
        }

    }
}