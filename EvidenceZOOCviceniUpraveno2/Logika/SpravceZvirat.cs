using EvidenceZOOCviceniUpraveno2.DTO.ZvirataDTO;
using EvidenceZOOCviceniUpraveno2.Entity;

namespace EvidenceZOOCviceniUpraveno2.Logika
{
    /// <summary>
    /// Třída zodpovědná za správu zvířat – přidávání, mazání, úpravy,
    /// čtení a vyhledávání. Pracuje s daty uloženými v instanci <see cref="Zoo"/>.
    /// </summary>
    class SpravceZvirat
    {
        private readonly Zoo zoo;

        public SpravceZvirat(Zoo zoo)
        {
            this.zoo = zoo;
        }

        private static ZvirePrehledDto MapujNaPrehledDto(Zvire zvire)
        {
            return new ZvirePrehledDto
            {
                Id = zvire.Id,
                Nazev = zvire.Nazev,
                DatumNarozeni = zvire.DatumNarozeni,
                Vek = zvire.Vek,
                Vaha = zvire.Vaha
            };
        }

        /// <summary>
        /// Vrátí přehled všech zvířat pro výpis.
        /// </summary>
        public List<ZvirePrehledDto> ZiskejPrehled()
        {
            return [.. zoo.Zvirata.Zvirata.Select(MapujNaPrehledDto)];
        }

        /// <summary>
        /// Přidá nové zvíře, vygeneruje pro něj ID a uloží samostatný soubor zvířete v rámci transakce.
        /// </summary>
        public VysledekOperace Pridat(NoveZvireDto dto)
        {
            // Vygenerování nového ID zvířete podle konfigurace
            var konfigurace = zoo.Zvirata.CisloKonfigurace;
            long puvodniPosledniCislo = konfigurace.PosledniCislo;
            string id = konfigurace.DalsiId();

            List<ZdravotniZaznam> zdravotniZaznamy = [];
            Zvire nove = new(
                dto.Nazev,
                dto.DatumNarozeni,
                dto.Vaha,
                dto.DatumPrijetiZJineZoo,
                zdravotniZaznamy,
                id);

            return Transakce.ProvedSUlozenim(
                akce: () => zoo.Zvirata.Zvirata.Add(nove),
                rollback: () =>
                {
                    zoo.Zvirata.Zvirata.Remove(nove);
                    konfigurace.PosledniCislo = puvodniPosledniCislo;
                },
                ulozeni: () =>
                {
                    // Nejdřív číselná řada (při selhání vznikne jen mezera, nikdy duplicita), potom zvíře
                    zoo.Zvirata.UlozCisloKonfiguraci();
                    zoo.Zvirata.UlozZvire(nove);
                },
                popisOperace: $"přidání zvířete '{nove.Nazev}'"
            );
        }

        /// <summary>
        /// Odstraní zvíře podle ID z evidence a smaže jeho soubor na disku v rámci transakce.
        /// </summary>
        public VysledekOperace Smazat(string id)
        {
            int index = zoo.Zvirata.Zvirata.FindIndex(z => z.Id == id);
            if (index < 0)
                return VysledekOperace.Selhani($"Zvíře s ID {id} nebylo nalezeno.");

            Zvire zvire = zoo.Zvirata.Zvirata[index];

            return Transakce.ProvedSUlozenim(
                akce: () => zoo.Zvirata.Zvirata.RemoveAt(index),
                rollback: () => zoo.Zvirata.Zvirata.Insert(index, zvire),
                ulozeni: () => zoo.Zvirata.SmazatZvireSoubor(zvire),
                popisOperace: $"smazání zvířete '{zvire.Nazev}'"
            );
        }

        /// <summary>
        /// Upraví základní údaje o zvířeti (název, narození, váha) a uloží změny v rámci transakce.
        /// </summary>
        public VysledekOperace Upravit(UpravaZvireteDto dto)
        {
            Zvire? zvire = zoo.Zvirata.Zvirata.FirstOrDefault(z => z.Id == dto.Id);
            if (zvire == null)
                return VysledekOperace.Selhani($"Zvíře s ID {dto.Id} nebylo nalezeno.");

            // Uložení původních hodnot a názvu souboru pro případný rollback i přejmenování
            string puvodniSoubor = zoo.Zvirata.SouborZvirete(zvire);
            string puvodniNazev = zvire.Nazev;
            DateOnly puvodniDatumNarozeni = zvire.DatumNarozeni;
            double puvodniVaha = zvire.Vaha;

            return Transakce.ProvedSUlozenim(
                akce: () =>
                {
                    zvire.Nazev = dto.Nazev;
                    zvire.DatumNarozeni = dto.DatumNarozeni;
                    zvire.Vaha = dto.Vaha;
                },
                rollback: () =>
                {
                    zvire.Nazev = puvodniNazev;
                    zvire.DatumNarozeni = puvodniDatumNarozeni;
                    zvire.Vaha = puvodniVaha;
                },
                ulozeni: () => zoo.Zvirata.UlozZvire(zvire, puvodniSoubor),
                popisOperace: $"úprava zvířete '{puvodniNazev}'"
            );
        }

        /// <summary>
        /// Vyhledá zvířata dle zadání textového řetězce v názvu.
        /// </summary>
        public List<ZvirePrehledDto> Vyhledat(string hledanyVyraz)
        {
            string hledany = hledanyVyraz.Trim().ToLower();

            return [.. zoo.Zvirata.Zvirata
                .Where(z => z.Nazev.Contains(hledany, StringComparison.CurrentCultureIgnoreCase))
                .Select(MapujNaPrehledDto)];
        }
    }
}