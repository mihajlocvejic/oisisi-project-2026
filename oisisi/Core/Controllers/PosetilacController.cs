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

            _kupovinaDAO.RemoveByPosetilac(brojClanskeKarte);

            foreach (Knjiga knjiga in _knjigaDAO.GetAll())
            {
                knjiga.KupciClanskeKarte.RemoveAll(k =>
                    EntityComparison.SameIdentifier(k, brojClanskeKarte));

                knjiga.ListaZeljaClanskeKarte.RemoveAll(k =>
                    EntityComparison.SameIdentifier(k, brojClanskeKarte));
            }

            return _dao.Remove(brojClanskeKarte);
        }

        public bool CanAddZelja()
        {
            return _dao.GetAll().Count > 0
                && _knjigaDAO.GetAll().Count > 0;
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
                EntityComparison.SameISBN(k, knjiga.ISBN)))
                return false;

            posetilac.ListaZeljaISBN.Add(knjiga.ISBN);
            knjiga.ListaZeljaClanskeKarte.Add(posetilac.BrojClanskeKarte);

            _dao.Save();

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
