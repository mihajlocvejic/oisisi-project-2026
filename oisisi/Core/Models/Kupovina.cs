using System;
using Core.Interfaces;
using System.Globalization;

namespace Core.Models
{
    public class Kupovina : ISerializable
    {
        public int Id { get; private set; }
        public DateTime DatumKupovine { get; set; }
        public int Ocena { get; set; }
        public string Komentar { get; set; }
        // Older six-field CSV rows have no historical price. Keep null and use the
        // current catalogue price only when calculating/displaying spending.
        public decimal? CenaPriKupovini { get; private set; }

        public decimal EfektivnaCena(Knjiga? knjiga) => CenaPriKupovini ?? knjiga?.Cena ?? 0m;

        public string BrojClanskeKarte { get; set; }
        public string ISBN { get; set; }

        public Kupovina()
        {
            BrojClanskeKarte = string.Empty;
            ISBN = string.Empty;
            Komentar = string.Empty;
        }

        public Kupovina(int id, string brojClanskeKarte, string isbn,
                        DateTime datumKupovine, int ocena, string komentar, decimal? cenaPriKupovini = null)
        {
            Id = id;
            BrojClanskeKarte = brojClanskeKarte;
            ISBN = isbn;
            DatumKupovine = datumKupovine;
            Ocena = ocena;
            Komentar = komentar;
            CenaPriKupovini = cenaPriKupovini;
        }

        public string[] ToCSV()
        {
            return new string[]
            {
                Id.ToString(CultureInfo.InvariantCulture),
                BrojClanskeKarte,
                ISBN,
                DatumKupovine.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Ocena.ToString(CultureInfo.InvariantCulture),
                Komentar,
                CenaPriKupovini?.ToString(CultureInfo.InvariantCulture) ?? string.Empty
            };
        }

        public void FromCSV(string[] values)
        {
            if (values.Length is not (6 or 7))
                throw new FormatException("Neispravan format kupovine. Ocekivano 6 ili 7 polja.");

            Id = int.Parse(values[0], CultureInfo.InvariantCulture);
            BrojClanskeKarte = values[1];
            ISBN = values[2];
            DatumKupovine = DateTime.ParseExact(
                values[3], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            Ocena = int.Parse(values[4], CultureInfo.InvariantCulture);
            Komentar = values[5];
            CenaPriKupovini = values.Length == 7 && !string.IsNullOrEmpty(values[6])
                ? decimal.Parse(values[6], CultureInfo.InvariantCulture)
                : null;
            if (CenaPriKupovini < 0)
                throw new FormatException("Cena kupovine ne moze biti negativna.");
        }

        public override string ToString()
        {
            return $"{Id} | {BrojClanskeKarte} | {ISBN} | " +
                   $"{DatumKupovine:dd.MM.yyyy.} | {Ocena}/5 | {Komentar}";
        }
    }
}