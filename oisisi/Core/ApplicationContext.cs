using Core.Controllers;
using Core.DAO;
using Core.Services;
using Core.Storage;
using Core.Utils;
using System.Linq;

namespace Core
{
    public class ApplicationContext
    {
        public AdresaController AdresaController { get; }
        public AutorController AutorController { get; }
        public PosetilacController PosetilacController { get; }
        public IzdavacController IzdavacController { get; }
        public KnjigaController KnjigaController { get; }
        public KupovinaController KupovinaController { get; }

        private readonly AdresaDAO adresaDAO;
        private readonly AutorDAO autorDAO;
        private readonly PosetilacDAO posetilacDAO;
        private readonly IzdavacDAO izdavacDAO;
        private readonly KnjigaDAO knjigaDAO;
        private readonly KupovinaDAO kupovinaDAO;
        private readonly AutorKnjigaDAO autorKnjigaDAO;

        public ApplicationContext()
        {
            adresaDAO = new(
                DataPaths.GetPath("adrese.csv"));

            autorDAO = new(
                DataPaths.GetPath("autori.csv"), adresaDAO);

            posetilacDAO = new(
                DataPaths.GetPath("posetioci.csv"), adresaDAO);

            izdavacDAO = new(
                DataPaths.GetPath("izdavaci.csv"), autorDAO);

            knjigaDAO = new(
                DataPaths.GetPath("knjige.csv"));

            kupovinaDAO = new(
                DataPaths.GetPath("kupovine.csv"));

            autorKnjigaDAO = new(
                DataPaths.GetPath("autor_knjiga.csv"));

            foreach (var posetilac in posetilacDAO.GetAll())
            {
                posetilac.Kupovine = kupovinaDAO.GetByPosetilac(
                    posetilac.BrojClanskeKarte);

                posetilac.ListaZeljaISBN = posetilac.ListaZeljaISBN
                    .Where(isbn => !posetilac.Kupovine.Any(k => EntityComparison.SameISBN(k.ISBN, isbn)))
                    .DistinctBy(isbn => EntityComparison.IdentifierKey(isbn.Replace("-", ""))).ToList();
                posetilac.IzracunajProsecnuOcenu();
            }

            foreach (var izdavac in izdavacDAO.GetAll())
            {
                izdavac.Knjige = knjigaDAO.GetAll()
                    .Where(k => EntityComparison.SameIdentifier(
                        k.SifraIzdavaca, izdavac.Sifra))
                    .ToList();
            }

            foreach (var knjiga in knjigaDAO.GetAll())
            {
                knjiga.KupciClanskeKarte = kupovinaDAO
                    .GetByISBN(knjiga.ISBN)
                    .Select(k => k.BrojClanskeKarte)
                    .Distinct()
                    .ToList();

                knjiga.ListaZeljaClanskeKarte = posetilacDAO.GetAll()
                    .Where(p => p.ListaZeljaISBN.Any(isbn =>
                        EntityComparison.SameISBN(isbn, knjiga.ISBN)))
                    .Select(p => p.BrojClanskeKarte)
                    .ToList();
            }

            AutorKnjigaService autorKnjigaService = new(
                autorDAO, knjigaDAO, autorKnjigaDAO);

            KupovinaController = new(
                kupovinaDAO, posetilacDAO, knjigaDAO);

            PosetilacController = new(
                posetilacDAO, kupovinaDAO, knjigaDAO, KupovinaController);

            IzdavacController = new(
                izdavacDAO, autorDAO, knjigaDAO, autorKnjigaService);

            AutorController = new(
                autorDAO, autorKnjigaService, izdavacDAO);

            KnjigaController = new(
                knjigaDAO, autorKnjigaService,
                kupovinaDAO, posetilacDAO, izdavacDAO);

            AdresaController = new(
                adresaDAO, autorDAO, PosetilacController);
        }

        public void SaveAll()
        {
            // Sve DAO klase moraju imati javnu metodu Save().
            adresaDAO.Save();
            autorDAO.Save();
            posetilacDAO.Save();
            izdavacDAO.Save();
            knjigaDAO.Save();
            kupovinaDAO.Save();
            autorKnjigaDAO.Save();
        }
    }
}