using System.Collections.Generic;
using Core.Models;
using Core.Serialization;
using Core.Utils;
using System.Linq;

namespace Core.DAO
{
    public class KupovinaDAO
    {
        private readonly List<Kupovina> _kupovine;
        private readonly Serializer<Kupovina> _serializer;
        private readonly string _fileName;

        public KupovinaDAO(string fileName)
        {
            _fileName = fileName;
            _serializer = new Serializer<Kupovina>();
            _kupovine = _serializer.FromCSV(_fileName);
        }

        private int GenerateId()
        {
            int maxId = 0;

            foreach (Kupovina kupovina in _kupovine)
            {
                if (kupovina.Id > maxId)
                    maxId = kupovina.Id;
            }

            return maxId + 1;
        }

        internal Kupovina Create(Kupovina kupovina) => new(
            GenerateId(), kupovina.BrojClanskeKarte, kupovina.ISBN,
            kupovina.DatumKupovine, kupovina.Ocena, kupovina.Komentar, kupovina.CenaPriKupovini);

        public void Add(Kupovina kupovina)
        {
            Kupovina nova = Create(kupovina);
            using var batch = new Storage.CsvBatch();
            StageSnapshot(batch, new List<Kupovina>(_kupovine) { nova });
            batch.Commit();
        }

        public bool Update(int id, Kupovina kupovina)
        {
            Kupovina? postojeca = GetById(id);
            if (postojeca == null || kupovina.Id != id)
                return false;

            using var batch = new Storage.CsvBatch();
            var rows = GetAll();
            rows[rows.IndexOf(postojeca)] = kupovina;
            StageSnapshot(batch, rows);
            batch.Commit();
            return true;
        }

        internal void StageLegacyPrices(Storage.CsvBatch batch, Knjiga book)
        {
            var missing = GetByISBN(book.ISBN).Where(k => k.CenaPriKupovini == null).ToHashSet();
            if (missing.Count == 0) return;

            // Cuvamo procenu pre promene cene, bez menjanja zivih objekata do uspesnog upisa.
            decimal price = book.Cena;
            var rows = _kupovine.Select(k => missing.Contains(k)
                ? new Kupovina(k.Id, k.BrojClanskeKarte, k.ISBN, k.DatumKupovine, k.Ocena, k.Komentar, price)
                : k).ToList();
            batch.Stage(_fileName, rows, () =>
            {
                foreach (var purchase in missing)
                    purchase.DopuniCenu(price);
            });
        }

        internal void StageSnapshot(Storage.CsvBatch batch, List<Kupovina> rows)
        {
            batch.Stage(_fileName, rows, () =>
            {
                _kupovine.Clear();
                _kupovine.AddRange(rows);
            });
        }

        public bool Remove(int id)
        {
            Kupovina? kupovina = GetById(id);

            if (kupovina == null)
                return false;

            var updated = new List<Kupovina>(_kupovine);
            updated.Remove(kupovina);
            _serializer.ToCSV(_fileName, updated);
            _kupovine.Remove(kupovina);

            return true;
        }

        public List<Kupovina> GetAll()
        {
            return new List<Kupovina>(_kupovine);
        }

        public Kupovina? GetById(int id)
        {
            return _kupovine.FirstOrDefault(k => k.Id == id);
        }

        public List<Kupovina> GetByPosetilac(string brojClanskeKarte)
        {
            return _kupovine.Where(k =>
                EntityComparison.SameIdentifier(
                    k.BrojClanskeKarte, brojClanskeKarte)).ToList();
        }

        public List<Kupovina> GetByISBN(string isbn)
        {
            return _kupovine.Where(k =>
                EntityComparison.SameISBN(k.ISBN, isbn)).ToList();
        }

        public void Save()
        {
            _serializer.ToCSV(_fileName, _kupovine);
        }

        public void RemoveByPosetilac(string brojClanskeKarte)
        {
            using var batch = new Storage.CsvBatch();
            StageRemoval(batch, k => EntityComparison.SameIdentifier(k.BrojClanskeKarte, brojClanskeKarte));
            batch.Commit();
        }

        internal void StageRemoval(Storage.CsvBatch batch, Predicate<Kupovina> matches)
        {
            var remaining = GetAll();
            if (remaining.RemoveAll(matches) > 0)
                batch.Stage(_fileName, remaining, () => _kupovine.RemoveAll(matches));
        }

        public void RemoveByISBN(string isbn)
        {
            int removed = _kupovine.RemoveAll(k =>
                EntityComparison.SameISBN(k.ISBN, isbn));

            if (removed > 0)
                Save();
        }
    }
}
