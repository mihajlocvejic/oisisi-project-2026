using Core.DAO;
using Core.Models;
using Core.Services;
using Core.Utils;
using Core.Validation;
using Core.Observer;

namespace Core.Controllers
{
    public class AutorController
    {
        private readonly AutorDAO _dao;
        private readonly AutorKnjigaService _service;
        private readonly IzdavacDAO _izdavacDAO;

        public AutorController(
            AutorDAO dao,
            AutorKnjigaService service,
            IzdavacDAO izdavacDAO)
        {
            ArgumentNullException.ThrowIfNull(dao);
            ArgumentNullException.ThrowIfNull(service);
            ArgumentNullException.ThrowIfNull(izdavacDAO);

            _dao = dao;
            _service = service;
            _izdavacDAO = izdavacDAO;
        }

        public bool Add(Autor? autor)
        {
            if (!AutorValidator.IsValid(autor)) return false;
            try { _dao.Add(autor!); return true; }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        public bool AddWithAddress(Autor autor, AdresaController addresses, out string error)
            => SaveWithAddress(null, autor, addresses, out error);

        public bool UpdateWithAddress(string id, Autor autor, AdresaController addresses, out string error)
        {
            error = "Izabrani autor nije pronađen ili je promenjen broj lične karte.";
            if (!AutorValidator.IsValidIdentityCard(id) || !AutorValidator.IsValid(autor)
                || !EntityComparison.SameIdentifier(id, autor.BrojLicneKarte) || GetById(id) == null)
                return false;
            if (IsPublisherChief(id) && autor.GodineIskustva < 5)
            {
                error = "Šef izdavača mora imati najmanje pet godina iskustva.";
                return false;
            }
            return SaveWithAddress(id, autor, addresses, out error);
        }

        private bool SaveWithAddress(string? id, Autor autor, AdresaController addresses, out string error)
        {
            error = "Proverite podatke autora.";
            if (!AutorValidator.IsValid(autor)) return false;
            if (id == null && _dao.GetById(autor.BrojLicneKarte) != null)
            {
                error = "Autor sa tim brojem lične karte već postoji.";
                return false;
            }

            var address = addresses.GetAll().FirstOrDefault(a => EntityComparison.SameAddress(a, autor.Adresa));
            bool isNew = address == null;
            if (isNew && !addresses.Add(autor.Adresa, out address, out error)) return false;

            bool saved = false;
            var original = autor.Adresa;
            try
            {
                autor.Adresa = address!;
                saved = id == null ? Add(autor) : Update(id, autor);
                error = saved ? string.Empty : "Autor nije sačuvan.";
                return saved;
            }
            finally
            {
                if (!saved)
                {
                    autor.Adresa = original;
                    if (isNew) addresses.Remove(address!.Id);
                }
            }
        }

        public bool Update(string brojLicneKarte, Autor? autor)
        {
            if (!AutorValidator.IsValidIdentityCard(brojLicneKarte)
                || !AutorValidator.IsValid(autor)
                || !EntityComparison.SameIdentifier(brojLicneKarte, autor!.BrojLicneKarte)
                || _dao.GetById(brojLicneKarte) == null) return false;

            if (IsPublisherChief(brojLicneKarte) && autor!.GodineIskustva < 5)
                return false;

            try { _dao.Update(autor); return true; }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
        }

        public bool Remove(string brojLicneKarte)
        {
            if (!AutorValidator.IsValidIdentityCard(brojLicneKarte)
                || _dao.GetById(brojLicneKarte) == null)
                return false;

            try
            {
                _service.ObrisiAutora(brojLicneKarte);

                foreach (Izdavac izdavac in _izdavacDAO.GetAll())
                {
                    izdavac.Autori.RemoveAll(a =>
                        EntityComparison.SameIdentifier(
                            a.BrojLicneKarte, brojLicneKarte));

                    if (izdavac.SefIzdavaca != null &&
                        EntityComparison.SameIdentifier(
                            izdavac.SefIzdavaca.BrojLicneKarte,
                            brojLicneKarte))
                    {
                        izdavac.SefIzdavaca = null;
                    }
                }

                _izdavacDAO.Save();

                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public Autor? GetById(string brojLicneKarte) =>
            AutorValidator.IsValidIdentityCard(brojLicneKarte) ? _dao.GetById(brojLicneKarte) : null;

        public void Subscribe(IObserver observer) => _dao.AutorSubject.Subscribe(observer);

        public void Unsubscribe(IObserver observer) => _dao.AutorSubject.Unsubscribe(observer);

        public List<Autor> GetAll() => _dao.GetAll();

        private bool IsPublisherChief(string brojLicneKarte)
        {
            return _izdavacDAO.GetAll().Any(i =>
                i.SefIzdavaca != null &&
                EntityComparison.SameIdentifier(
                    i.SefIzdavaca.BrojLicneKarte, brojLicneKarte));
        }
    }
}
