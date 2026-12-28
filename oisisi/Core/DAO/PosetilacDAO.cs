using System.Collections.Generic;
using System.Linq;
using Core.Models;
using Core.Serialization;
using Core.Utils;
using Core.Observer;

namespace Core.DAO
{
    public class PosetilacDAO
    {
        public Subject PosetilacSubject { get; } = new();

        private readonly AdresaDAO _adresaDAO;
        private readonly List<Posetilac> _posetioci;
        private readonly Serializer<Posetilac> _serializer;
        private readonly string _fileName;

        public PosetilacDAO(string fileName, AdresaDAO adresaDAO)
        {
            _fileName = fileName;
            _serializer = new Serializer<Posetilac>();
            _adresaDAO = adresaDAO;
            _posetioci = _serializer.FromCSV(_fileName);

            foreach (Posetilac posetilac in _posetioci)
            {
                posetilac.Adresa = _adresaDAO.GetById(posetilac.Adresa.Id)
                    ?? throw new FormatException("Povezana adresa ne postoji.");
            }
        }

        public bool Add(Posetilac posetilac)
        {
            if (GetById(posetilac.BrojClanskeKarte) != null)
                return false;

            Adresa? adresa = _adresaDAO.GetById(posetilac.Adresa.Id);

            if (adresa == null)
                return false;

            posetilac.Adresa = adresa;
            var updated = new List<Posetilac>(_posetioci) { posetilac };
            _serializer.ToCSV(_fileName, updated);
            _posetioci.Add(posetilac);

            PosetilacSubject.NotifyObservers();
            return true;
        }

        public bool Update(string brojClanskeKarte, Posetilac posetilac)
        {
            Posetilac? postojeci = GetById(brojClanskeKarte);

            if (postojeci == null ||
                postojeci.BrojClanskeKarte != posetilac.BrojClanskeKarte)
                return false;

            Adresa? adresa = _adresaDAO.GetById(posetilac.Adresa.Id);

            if (adresa == null)
                return false;

            var prethodniPodaci = (postojeci.Ime, postojeci.Prezime,
                postojeci.DatumRodjenja, postojeci.Adresa, postojeci.KontaktTelefon,
                postojeci.Email, postojeci.GodinaClanstva, postojeci.Status);
            (postojeci.Ime, postojeci.Prezime, postojeci.DatumRodjenja,
                postojeci.Adresa, postojeci.KontaktTelefon, postojeci.Email,
                postojeci.GodinaClanstva, postojeci.Status) =
                (posetilac.Ime, posetilac.Prezime, posetilac.DatumRodjenja,
                adresa, posetilac.KontaktTelefon, posetilac.Email,
                posetilac.GodinaClanstva, posetilac.Status);

            try
            {
                Save();
            }
            catch
            {
                (postojeci.Ime, postojeci.Prezime, postojeci.DatumRodjenja,
                    postojeci.Adresa, postojeci.KontaktTelefon, postojeci.Email,
                    postojeci.GodinaClanstva, postojeci.Status) = prethodniPodaci;
                throw;
            }
            PosetilacSubject.NotifyObservers();
            return true;
        }

        public bool Remove(string brojClanskeKarte)
        {
            Posetilac? posetilac = GetById(brojClanskeKarte);

            if (posetilac == null)
                return false;

            using var batch = new Storage.CsvBatch();
            StageRemoval(batch, posetilac);
            batch.Commit();
            PosetilacSubject.NotifyObservers();
            return true;
        }

        public List<Posetilac> GetAll() => new(_posetioci);

        public Posetilac? GetById(string brojClanskeKarte)
        {
            return _posetioci.FirstOrDefault(p =>
                EntityComparison.SameIdentifier(
                    p.BrojClanskeKarte, brojClanskeKarte));
        }

        internal void StageRemoval(Storage.CsvBatch batch, Posetilac posetilac)
        {
            var remaining = GetAll();
            if (!remaining.Remove(posetilac))
                throw new InvalidOperationException("Posetilac nije pronadjen.");
            batch.Stage(_fileName, remaining, () => _posetioci.Remove(posetilac));
        }

        internal void StagePurchaseChanges(Storage.CsvBatch batch,
            IReadOnlyDictionary<Posetilac, (List<Kupovina> Kupovine, List<string> Zelje)> changes)
        {
            var rows = GetAll();
            for (int i = 0; i < rows.Count; i++)
            {
                var p = rows[i];
                if (!changes.TryGetValue(p, out var change)) continue;
                var updated = new Posetilac(p.Ime, p.Prezime, p.DatumRodjenja, p.Adresa,
                    p.KontaktTelefon, p.Email, p.BrojClanskeKarte, p.GodinaClanstva, p.Status)
                {
                    Kupovine = change.Kupovine,
                    ListaZeljaISBN = change.Zelje
                };
                updated.IzracunajProsecnuOcenu();
                rows[i] = updated;
            }

            batch.Stage(_fileName, rows, () =>
            {
                foreach (var (visitor, change) in changes)
                {
                    visitor.Kupovine = change.Kupovine;
                    visitor.ListaZeljaISBN = change.Zelje;
                    visitor.IzracunajProsecnuOcenu();
                }
            });
        }

        internal void StageBookRemoval(Storage.CsvBatch batch, string isbn)
        {
            bool Same(string value) => EntityComparison.SameISBN(value, isbn);
            var rows = GetAll();
            var changes = new List<(Posetilac Original, Posetilac Updated)>();
            for (int i = 0; i < rows.Count; i++)
            {
                var p = rows[i];
                if (!p.ListaZeljaISBN.Any(Same) && !p.Kupovine.Any(k => Same(k.ISBN))) continue;
                var updated = new Posetilac(p.Ime, p.Prezime, p.DatumRodjenja, p.Adresa, p.KontaktTelefon,
                    p.Email, p.BrojClanskeKarte, p.GodinaClanstva, p.Status)
                {
                    Kupovine = p.Kupovine.Where(k => !Same(k.ISBN)).ToList(),
                    ListaZeljaISBN = p.ListaZeljaISBN.Where(i => !Same(i)).ToList()
                };
                updated.IzracunajProsecnuOcenu();
                rows[i] = updated;
                changes.Add((p, updated));
            }
            if (changes.Count == 0) return;
            batch.Stage(_fileName, rows, () =>
            {
                foreach (var (original, updated) in changes)
                {
                    original.Kupovine = updated.Kupovine;
                    original.ListaZeljaISBN = updated.ListaZeljaISBN;
                    original.IzracunajProsecnuOcenu();
                }
            });
        }

        public void Save()
        {
            _serializer.ToCSV(_fileName, _posetioci);
        }
    }
}
