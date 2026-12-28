using System.IO;
using System;
using System.Collections.Generic;
using System.Globalization;
using Core.Controllers;
using Core.Models;
using Core.Validation;

namespace ConsoleClient.Views
{
    public class KupovinaConsoleView
    {
        private readonly KupovinaController _controller;

        public KupovinaConsoleView(KupovinaController controller)
        {
            _controller = controller;
        }

        public void AddKupovina()
        {
            if (!_controller.CanAddPurchase())
            {
                Console.WriteLine("Prvo morate dodati posetioca i knjigu.");
                return;
            }

            string brojClanskeKarte = ReadMembershipCard("Broj clanske karte: ");
            string isbn = ReadISBN("ISBN knjige: ");
            DateTime datumKupovine = ReadDate("Datum kupovine (dd.MM.yyyy): ");
            int ocena = ReadOcena("Ocena (1-5): ");
            string komentar = ReadKomentar("Komentar: ");

            Kupovina kupovina = new Kupovina(
                0, brojClanskeKarte, isbn,
                datumKupovine, ocena, komentar
            );

            RunWrite(() => _controller.Add(kupovina),
                "Kupovina je uspesno dodata.",
                "Kupovina nije dodata. Podaci nisu validni ili kupovina vec postoji.");
        }

        public void UpdateKupovina()
        {
            Console.Write("Unesite ID kupovine za izmenu: ");

            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                Console.WriteLine("Neispravan ID.");
                return;
            }

            Kupovina? postojeca = _controller.GetById(id);

            if (postojeca == null)
            {
                Console.WriteLine("Kupovina nije pronadjena.");
                return;
            }

            Console.WriteLine($"Trenutni podaci: {postojeca}");

            string brojClanskeKarte = ReadMembershipCard("Novi broj clanske karte: ");
            string isbn = ReadISBN("Novi ISBN knjige: ");
            DateTime datumKupovine = ReadDate("Novi datum kupovine (dd.MM.yyyy): ");
            int ocena = ReadOcena("Nova ocena (1-5): ");
            string komentar = ReadKomentar("Novi komentar: ");

            Kupovina izmenjena = new Kupovina(
                id, brojClanskeKarte, isbn,
                datumKupovine, ocena, komentar
            );

            RunWrite(() => _controller.Update(id, izmenjena),
                "Kupovina je uspesno izmenjena.",
                "Izmena kupovine nije uspela.");
        }

        public void RemoveKupovina()
        {
            Console.Write("Unesite ID kupovine za brisanje: ");

            if (!int.TryParse(Console.ReadLine(), out int id))
            {
                Console.WriteLine("Neispravan ID.");
                return;
            }

            RunWrite(() => _controller.Remove(id),
                "Kupovina je ponistena. Knjiga je vracena na listu zelja ako vise nije kupljena.",
                "Kupovina nije pronadjena.");
        }

        private static void RunWrite(Func<bool> operation, string success, string failure)
        {
            try
            {
                Console.WriteLine(operation() ? success : failure);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine(ex.Data.Contains("RollbackError")
                    ? "Vracanje prethodnog stanja nije uspelo. Proverite CSV datoteke."
                    : "Upis nije uspeo. Proverite pristup CSV datotekama i pokusajte ponovo.");
            }
        }

        public void ShowKupovine()
        {
            List<Kupovina> kupovine = _controller.GetAll();

            if (kupovine.Count == 0)
            {
                Console.WriteLine("Nema evidentiranih kupovina.");
                return;
            }

            Console.WriteLine("Evidentirane kupovine:");

            foreach (Kupovina kupovina in kupovine)
            {
                Console.WriteLine(kupovina);
            }
        }

        public void ShowMenu()
        {
            while (true)
            {
                Console.WriteLine("\n--- Upravljanje kupovinama ---");
                Console.WriteLine("1. Dodavanje kupovine");
                Console.WriteLine("2. Izmena kupovine");
                Console.WriteLine("3. Ponistavanje kupovine");
                Console.WriteLine("4. Prikaz kupovina");
                Console.WriteLine("0. Izlaz");
                Console.Write("Izaberite opciju: ");

                switch (Console.ReadLine())
                {
                    case "1":
                        AddKupovina();
                        break;
                    case "2":
                        UpdateKupovina();
                        break;
                    case "3":
                        RemoveKupovina();
                        break;
                    case "4":
                        ShowKupovine();
                        break;
                    case "0":
                        return;
                    default:
                        Console.WriteLine("Neispravna opcija.");
                        break;
                }
            }
        }

        private string ReadMembershipCard(string message)
        {
            while (true)
            {
                Console.Write(message);
                string card = Console.ReadLine()?.Trim() ?? string.Empty;

                if (!PosetilacValidator.IsValidMembershipCard(card))
                {
                    Console.WriteLine("Neispravan format. Primer: SK-1-2023.");
                    continue;
                }

                if (!_controller.PosetilacExists(card))
                {
                    Console.WriteLine("Posetilac ne postoji.");
                    continue;
                }

                return card;
            }
        }

        private string ReadISBN(string message)
        {
            while (true)
            {
                Console.Write(message);
                string isbn = Console.ReadLine()?.Trim() ?? string.Empty;

                if (!KupovinaValidator.IsValidISBN(isbn))
                {
                    Console.WriteLine("Neispravan ISBN.");
                    continue;
                }

                if (!_controller.KnjigaExists(isbn))
                {
                    Console.WriteLine("Knjiga ne postoji.");
                    continue;
                }

                return isbn;
            }
        }

        private DateTime ReadDate(string message)
        {
            while (true)
            {
                Console.Write(message);

                if (DateTime.TryParseExact(
                    Console.ReadLine(),
                    "dd.MM.yyyy",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime date)
                    && KupovinaValidator.IsValidPurchaseDate(date))
                {
                    return date;
                }

                Console.WriteLine("Neispravan datum kupovine.");
            }
        }

        private int ReadOcena(string message)
        {
            while (true)
            {
                Console.Write(message);

                if (int.TryParse(Console.ReadLine(), out int ocena)
                    && KupovinaValidator.IsValidRating(ocena))
                {
                    return ocena;
                }

                Console.WriteLine("Ocena mora biti od 1 do 5.");
            }
        }

        private string ReadKomentar(string message)
        {
            while (true)
            {
                Console.Write(message);
                string komentar = Console.ReadLine()?.Trim() ?? string.Empty;

                if (KupovinaValidator.IsValidComment(komentar))
                    return komentar;

                Console.WriteLine("Komentar sadrzi nedozvoljene znakove.");
            }
        }
    }
}