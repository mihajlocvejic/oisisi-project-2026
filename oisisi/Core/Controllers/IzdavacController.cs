using Core.DAO;
using Core.Models;
using Core.Services;
using Core.Utils;
using Core.Validation;
using System.Collections.Generic;
using System.Linq;

namespace Core.Controllers
{
    public class IzdavacController
    {
        private readonly IzdavacDAO _dao;
        private readonly AutorDAO _autorDAO;
        private readonly KnjigaDAO _knjigaDAO;
        private readonly AutorKnjigaService _autorKnjigaService;

        public IzdavacController(
            IzdavacDAO dao,
            AutorDAO autorDAO,
            KnjigaDAO knjigaDAO, AutorKnjigaService autorKnjigaService)
        {
            _dao = dao;
            _autorDAO = autorDAO;
            _knjigaDAO = knjigaDAO;
            _autorKnjigaService = autorKnjigaService;
        }

        public bool Add(Izdavac izdavac)
        {
            if (!IzdavacValidator.IsValid(izdavac))
                return false;

            if (!ValidateRelations(izdavac))
                return false;

            return _dao.Add(izdavac);
        }

        public bool Update(string sifra, Izdavac izdavac)
        {
            if (!IzdavacValidator.IsValid(izdavac))
                return false;

            if (!EntityComparison.SameIdentifier(sifra, izdavac.Sifra) || !ValidateRelations(izdavac))
                return false;

            return _dao.Update(sifra, izdavac);
        }

        public bool Remove(string sifra)
        {
            if (_knjigaDAO.GetAll().Any(k =>
                EntityComparison.SameIdentifier(k.SifraIzdavaca, sifra)))
                return false;

            return _dao.Remove(sifra);
        }

        private bool ValidateRelations(Izdavac izdavac)
        {
            List<Autor> autori = new List<Autor>();

            foreach (Autor autor in izdavac.Autori)
            {
                Autor? postojeci = _autorDAO.GetById(autor.BrojLicneKarte);

                if (postojeci == null)
                    return false;

                if (autori.Any(a => EntityComparison.SameIdentifier(
                    a.BrojLicneKarte, postojeci.BrojLicneKarte)))
                    return false;

                autori.Add(postojeci);
            }

            Autor? sef = null;

            if (izdavac.SefIzdavaca != null)
            {
                sef = _autorDAO.GetById(
                    izdavac.SefIzdavaca.BrojLicneKarte);

                if (sef == null || sef.GodineIskustva < 5)
                    return false;

                if (!GetKandidatiZaSefa(izdavac.Sifra).Any(a =>
                    EntityComparison.SameIdentifier(a.BrojLicneKarte, sef.BrojLicneKarte)))
                    return false;

                if (!autori.Contains(sef))
                    autori.Add(sef);
            }

            izdavac.Autori = autori;
            izdavac.SefIzdavaca = sef;

            return true;
        }

        public List<Izdavac> GetAll()
        {
            List<Izdavac> izdavaci = _dao.GetAll();

            foreach (Izdavac izdavac in izdavaci)
            {
                izdavac.Knjige = GetKnjigeIzdavaca(izdavac.Sifra);
            }

            return izdavaci;
        }

        public Izdavac? GetById(string sifra)
        {
            Izdavac? izdavac = _dao.GetById(sifra);

            if (izdavac != null)
            {
                izdavac.Knjige = GetKnjigeIzdavaca(izdavac.Sifra);
            }

            return izdavac;
        }

        public Autor? GetAutorById(string brojLicneKarte)
        {
            return _autorDAO.GetById(brojLicneKarte);
        }

        public List<Autor> GetAllAutori()
        {
            return _autorDAO.GetAll();
        }

        public List<Autor> GetKandidatiZaSefa(string sifra) => GetAutoriIzdavaca(sifra);

        public List<Autor> GetAutoriIzdavaca(string sifra)
        {
            if (_dao.GetById(sifra) == null) return new List<Autor>();
            return GetKnjigeIzdavaca(sifra)
                .SelectMany(k => _autorKnjigaService.GetAutoriKnjige(k.ISBN))
                .DistinctBy(a => EntityComparison.IdentifierKey(a.BrojLicneKarte))
                .ToList();
        }

        public bool PostaviSefa(string sifra, string brojLicneKarte, out string error)
        {
            error = "Izabrani autor nije izdavao knjige kod ovog izdavaca.";
            var izdavac = _dao.GetById(sifra);
            var autor = GetKandidatiZaSefa(sifra).FirstOrDefault(a =>
                EntityComparison.SameIdentifier(a.BrojLicneKarte, brojLicneKarte));
            if (izdavac == null || autor == null) return false;
            if (autor.GodineIskustva < 5)
            {
                error = "Sef izdavaca mora imati najmanje 5 godina iskustva.";
                return false;
            }

            var autori = new List<Autor>(izdavac.Autori);
            if (!autori.Any(a => EntityComparison.SameIdentifier(a.BrojLicneKarte, autor.BrojLicneKarte)))
                autori.Add(autor);
            var updated = new Izdavac(izdavac.Sifra, izdavac.Naziv, autor, autori);
            bool success = Update(izdavac.Sifra, updated);
            error = success ? string.Empty : "Sef izdavaca nije sacuvan.";
            return success;
        }

        public List<Knjiga> GetKnjigeIzdavaca(string sifra)
        {
            return _knjigaDAO.GetAll()
                .Where(k => EntityComparison.SameIdentifier(
                    k.SifraIzdavaca, sifra))
                .ToList();
        }
    }
}
