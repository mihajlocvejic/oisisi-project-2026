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

            _posetioci.Remove(posetilac);
            Save();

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

        public void Save()
        {
            _serializer.ToCSV(_fileName, _posetioci);
        }
    }
}
