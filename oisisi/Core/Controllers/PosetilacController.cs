using System.Collections.Generic;
using Core.DAO;
using Core.Models;
using Core.Validation;
using Core.Utils;
using Core.Observer;

namespace Core.Controllers
{
    public class PosetilacController
    {
        private readonly PosetilacDAO _dao;
        private readonly KupovinaDAO _kupovinaDAO;
        private readonly KnjigaDAO _knjigaDAO;

        public PosetilacController(
            PosetilacDAO dao,
            KupovinaDAO kupovinaDAO,
            KnjigaDAO knjigaDAO)
        {
            _dao = dao;
            _kupovinaDAO = kupovinaDAO;
            _knjigaDAO = knjigaDAO;
        }

        public bool Add(Posetilac posetilac)
        {
            if (!PosetilacValidator.IsValid(posetilac))
                return false;

            return _dao.Add(posetilac);
        }

        public bool Update(string brojClanskeKarte, Posetilac posetilac)
        {
            if (!PosetilacValidator.IsValid(posetilac))
                return false;

            return _dao.Update(brojClanskeKarte, posetilac);
        }

        public bool AddWithAddress(Posetilac posetilac, AdresaController adrese, out string error)
            => SaveWithAddress(null, posetilac, adrese, out error);

        public bool UpdateWithAddress(string brojClanskeKarte, Posetilac posetilac,
            AdresaController adrese, out string error)
            => SaveWithAddress(brojClanskeKarte, posetilac, adrese, out error);

        private bool SaveWithAddress(string? brojClanskeKarte, Posetilac posetilac,
            AdresaController adrese, out string error)
        {
            error = "Proverite podatke posetioca.";
            if (!PosetilacValidator.IsValid(posetilac))
                return false;

            if (brojClanskeKarte == null)
            {
                if (GetById(posetilac.BrojClanskeKarte) != null)
                {
                    error = "Posetilac sa tim brojem članske karte već postoji.";
                    return false;
                }
            }
            else if (GetById(brojClanskeKarte)?.BrojClanskeKarte != posetilac.BrojClanskeKarte)
            {
                error = "Posetilac nije pronađen ili je promenjen broj članske karte.";
                return false;
            }

            Adresa originalnaAdresa = posetilac.Adresa;
            Adresa? adresa = adrese.GetAll().FirstOrDefault(a =>
                EntityComparison.SameAddress(a, originalnaAdresa));
            bool novaAdresa = adresa == null;
            if (novaAdresa && !adrese.Add(originalnaAdresa, out adresa, out error))
                return false;

            bool sacuvan = false;
            try
            {
                posetilac.Adresa = adresa!;
                sacuvan = brojClanskeKarte == null
                    ? Add(posetilac)
                    : Update(brojClanskeKarte, posetilac);
                error = sacuvan ? string.Empty : "Posetilac nije sačuvan.";
                return sacuvan;
            }
            finally
            {
                if (!sacuvan)
                {
                    posetilac.Adresa = originalnaAdresa;
                    if (novaAdresa)
                        adrese.Remove(adresa!.Id);
                }
            }
        }

        public bool Remove(string brojClanskeKarte)
        {
            Posetilac? posetilac = _dao.GetById(brojClanskeKarte);

            if (posetilac == null)
                return false;

            using var batch = new Storage.CsvBatch();
            _kupovinaDAO.StageRemoval(batch, k =>
                EntityComparison.SameIdentifier(k.BrojClanskeKarte, posetilac.BrojClanskeKarte));
            _dao.StageRemoval(batch, posetilac);
            batch.Commit();

            // These inverse links are rebuilt from the two CSV files on startup.
            foreach (Knjiga knjiga in _knjigaDAO.GetAll())
            {
                knjiga.KupciClanskeKarte.RemoveAll(k =>
                    EntityComparison.SameIdentifier(k, posetilac.BrojClanskeKarte));
                knjiga.ListaZeljaClanskeKarte.RemoveAll(k =>
                    EntityComparison.SameIdentifier(k, posetilac.BrojClanskeKarte));
            }

            _dao.PosetilacSubject.NotifyObservers();
            _knjigaDAO.KnjigaSubject.NotifyObservers();
            return true;
        }

        public bool UpisiKupovinu(string brojClanskeKarte, string isbn, DateTime datum, int ocena)
        {
            var kupovina = new Kupovina(0, brojClanskeKarte, isbn, datum.Date, ocena, string.Empty);
            if (!KupovinaValidator.IsValid(kupovina))
                return false;

            var posetilac = _dao.GetById(brojClanskeKarte);
            var knjiga = _knjigaDAO.GetByISBN(isbn);
            if (posetilac == null || knjiga == null ||
                !posetilac.ListaZeljaISBN.Any(i => EntityComparison.SameISBN(i, knjiga.ISBN)))
                return false;

            kupovina.BrojClanskeKarte = posetilac.BrojClanskeKarte;
            kupovina.ISBN = knjiga.ISBN;
            var kupovine = _kupovinaDAO.GetByPosetilac(posetilac.BrojClanskeKarte);
            if (kupovine.Any(k => EntityComparison.SameISBN(k.ISBN, knjiga.ISBN)))
                return false;

            var stareZelje = posetilac.ListaZeljaISBN;
            var stareKupovine = posetilac.Kupovine;
            posetilac.ListaZeljaISBN = stareZelje.Where(i => !EntityComparison.SameISBN(i, knjiga.ISBN)).ToList();
            kupovine.Add(kupovina);
            posetilac.Kupovine = kupovine;
            posetilac.IzracunajProsecnuOcenu();
            bool sacuvan = false;
            try
            {
                _dao.Save();
                sacuvan = true;
                _kupovinaDAO.Add(kupovina);
            }
            catch (Exception error)
            {
                posetilac.ListaZeljaISBN = stareZelje;
                posetilac.Kupovine = stareKupovine;
                posetilac.IzracunajProsecnuOcenu();
                if (sacuvan)
                {
                    try { _dao.Save(); }
                    catch (Exception rollbackError) { error.Data["RollbackError"] = rollbackError; }
                }
                throw;
            }

            // DAO dodeljuje ID prilikom upisa.
            posetilac.Kupovine = _kupovinaDAO.GetByPosetilac(posetilac.BrojClanskeKarte);
            knjiga.ListaZeljaClanskeKarte.RemoveAll(id => EntityComparison.SameIdentifier(id, posetilac.BrojClanskeKarte));
            if (!knjiga.KupciClanskeKarte.Any(id => EntityComparison.SameIdentifier(id, posetilac.BrojClanskeKarte)))
                knjiga.KupciClanskeKarte.Add(posetilac.BrojClanskeKarte);
            _dao.PosetilacSubject.NotifyObservers();
            return true;
        }

        public bool PonistiKupovinu(string brojClanskeKarte, int kupovinaId)
        {
            Posetilac? posetilac = _dao.GetById(brojClanskeKarte);
            Kupovina? kupovina = _kupovinaDAO.GetById(kupovinaId);
            if (posetilac == null || kupovina == null ||
                !EntityComparison.SameIdentifier(kupovina.BrojClanskeKarte, posetilac.BrojClanskeKarte))
                return false;

            Knjiga? knjiga = _knjigaDAO.GetByISBN(kupovina.ISBN);
            if (knjiga == null)
                return false;

            var stareKupovine = posetilac.Kupovine;
            var stareZelje = posetilac.ListaZeljaISBN;
            posetilac.Kupovine = _kupovinaDAO.GetByPosetilac(posetilac.BrojClanskeKarte)
                .Where(k => k.Id != kupovinaId).ToList();
            posetilac.ListaZeljaISBN = new(stareZelje);
            // Ako postoji jos jedna kupovina iste knjige, ona je i dalje kupljena.
            if (!posetilac.Kupovine.Any(k => EntityComparison.SameISBN(k.ISBN, knjiga.ISBN)) &&
                !posetilac.ListaZeljaISBN.Any(isbn => EntityComparison.SameISBN(isbn, knjiga.ISBN)))
                posetilac.ListaZeljaISBN.Add(knjiga.ISBN);
            posetilac.IzracunajProsecnuOcenu();

            bool posetilacSacuvan = false;
            try
            {
                _dao.Save();
                posetilacSacuvan = true;
                if (!_kupovinaDAO.Remove(kupovinaId))
                {
                    posetilac.Kupovine = stareKupovine;
                    posetilac.ListaZeljaISBN = stareZelje;
                    posetilac.IzracunajProsecnuOcenu();
                    _dao.Save();
                    return false;
                }
            }
            catch (Exception error)
            {
                posetilac.Kupovine = stareKupovine;
                posetilac.ListaZeljaISBN = stareZelje;
                posetilac.IzracunajProsecnuOcenu();
                if (posetilacSacuvan)
                {
                    try { _dao.Save(); }
                    catch (Exception rollbackError) { error.Data["RollbackError"] = rollbackError; }
                }
                throw;
            }

            knjiga.KupciClanskeKarte = _kupovinaDAO.GetByISBN(knjiga.ISBN)
                .Select(k => k.BrojClanskeKarte).Distinct().ToList();
            knjiga.ListaZeljaClanskeKarte = _dao.GetAll()
                .Where(p => p.ListaZeljaISBN.Any(isbn => EntityComparison.SameISBN(isbn, knjiga.ISBN)))
                .Select(p => p.BrojClanskeKarte).ToList();
            _dao.PosetilacSubject.NotifyObservers();
            return true;
        }

        public bool CanAddZelja()
        {
            return _dao.GetAll().Count > 0
                && _knjigaDAO.GetAll().Count > 0;
        }

        public List<Knjiga> GetDostupneKnjigeZaZelju(string brojClanskeKarte)
        {
            Posetilac? posetilac = _dao.GetById(brojClanskeKarte);
            if (posetilac == null)
                return new List<Knjiga>();

            var kupovine = _kupovinaDAO.GetByPosetilac(posetilac.BrojClanskeKarte);
            return _knjigaDAO.GetAll()
                .Where(knjiga => !kupovine.Any(k => EntityComparison.SameISBN(k.ISBN, knjiga.ISBN)) &&
                    !posetilac.ListaZeljaISBN.Any(isbn => EntityComparison.SameISBN(isbn, knjiga.ISBN)))
                .ToList();
        }

        public bool AddZelja(string brojClanskeKarte, string isbn)
        {
            if (!PosetilacValidator.IsValidMembershipCard(brojClanskeKarte)
                || !KnjigaValidator.IsValidISBN(isbn))
                return false;

            Posetilac? posetilac = _dao.GetById(brojClanskeKarte);
            Knjiga? knjiga = _knjigaDAO.GetByISBN(isbn);

            if (posetilac == null || knjiga == null)
                return false;

            if (posetilac.ListaZeljaISBN.Exists(k =>
                EntityComparison.SameISBN(k, knjiga.ISBN)) ||
                _kupovinaDAO.GetByPosetilac(posetilac.BrojClanskeKarte).Any(k =>
                    EntityComparison.SameISBN(k.ISBN, knjiga.ISBN)))
                return false;

            posetilac.ListaZeljaISBN.Add(knjiga.ISBN);
            try
            {
                _dao.Save();
            }
            catch
            {
                posetilac.ListaZeljaISBN.Remove(knjiga.ISBN);
                throw;
            }

            if (!knjiga.ListaZeljaClanskeKarte.Any(id =>
                EntityComparison.SameIdentifier(id, posetilac.BrojClanskeKarte)))
                knjiga.ListaZeljaClanskeKarte.Add(posetilac.BrojClanskeKarte);
            _dao.PosetilacSubject.NotifyObservers();
            return true;
        }

        public bool RemoveZelja(string brojClanskeKarte, string isbn)
        {
            if (!PosetilacValidator.IsValidMembershipCard(brojClanskeKarte)
                || !KnjigaValidator.IsValidISBN(isbn))
                return false;

            Posetilac? posetilac = _dao.GetById(brojClanskeKarte);
            Knjiga? knjiga = _knjigaDAO.GetByISBN(isbn);

            if (posetilac == null || knjiga == null)
                return false;

            var prethodneZelje = posetilac.ListaZeljaISBN.ToList();
            if (posetilac.ListaZeljaISBN.RemoveAll(k =>
                EntityComparison.SameISBN(k, knjiga.ISBN)) == 0)
                return false;

            try
            {
                _dao.Save();
            }
            catch
            {
                posetilac.ListaZeljaISBN.Clear();
                posetilac.ListaZeljaISBN.AddRange(prethodneZelje);
                throw;
            }

            knjiga.ListaZeljaClanskeKarte.RemoveAll(k =>
                EntityComparison.SameIdentifier(k, posetilac.BrojClanskeKarte));

            _dao.PosetilacSubject.NotifyObservers();

            return true;
        }

        public List<Posetilac> GetPosetiociSaZeljama(IEnumerable<string> isbns)
        {
            var trazeneKnjige = isbns.ToList();
            return _dao.GetAll().Where(p => p.ListaZeljaISBN.Any(zelja =>
                trazeneKnjige.Any(isbn => EntityComparison.SameISBN(zelja, isbn)))).ToList();
        }

        public List<Posetilac> GetPosetiociSaObeZelje(string prviIsbn, string drugiIsbn)
        {
            if (!ValidBookPair(prviIsbn, drugiIsbn)) return new List<Posetilac>();
            return _dao.GetAll().Where(p => p.ListaZeljaISBN.Any(isbn => EntityComparison.SameISBN(isbn, prviIsbn)) &&
                p.ListaZeljaISBN.Any(isbn => EntityComparison.SameISBN(isbn, drugiIsbn))).ToList();
        }

        public List<Posetilac> GetPosetiociKupiliPrvuNeDrugu(string prviIsbn, string drugiIsbn)
        {
            if (!ValidBookPair(prviIsbn, drugiIsbn)) return new List<Posetilac>();
            var prviKupci = _kupovinaDAO.GetByISBN(prviIsbn).Select(k => EntityComparison.IdentifierKey(k.BrojClanskeKarte)).ToHashSet();
            var drugiKupci = _kupovinaDAO.GetByISBN(drugiIsbn).Select(k => EntityComparison.IdentifierKey(k.BrojClanskeKarte)).ToHashSet();
            return _dao.GetAll().Where(p => prviKupci.Contains(EntityComparison.IdentifierKey(p.BrojClanskeKarte)) &&
                !drugiKupci.Contains(EntityComparison.IdentifierKey(p.BrojClanskeKarte))).ToList();
        }

        private bool ValidBookPair(string prviIsbn, string drugiIsbn) =>
            !EntityComparison.SameISBN(prviIsbn, drugiIsbn) &&
            _knjigaDAO.GetByISBN(prviIsbn) != null && _knjigaDAO.GetByISBN(drugiIsbn) != null;

        public Posetilac? GetById(string brojClanskeKarte)
        {
            return _dao.GetById(brojClanskeKarte);
        }

        public List<Posetilac> GetAll()
        {
            return _dao.GetAll();
        }

        public void Subscribe(IObserver observer) =>
            _dao.PosetilacSubject.Subscribe(observer);

        public void Unsubscribe(IObserver observer) =>
            _dao.PosetilacSubject.Unsubscribe(observer);
    }
}
