using EvidenceZOOCviceniUpraveno2.DTO.PokladnaDTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Enumy;
using PohybHelper;

namespace EvidenceZOOCviceniUpraveno2.Logika
{
    /// <summary>
    /// Třída SpravcePokladny zajišťuje kompletní logiku prodeje, storna a úpravy ceníku.
    /// Neobsahuje žádný vstup ani výstup do konzole.
    /// Využívá primární konstruktor C# pro předání instance zOO.
    /// </summary>
    internal class SpravcePokladny(Zoo zoo)
    {
        // Uložení odkazu na hlavní objekt Zoo pro přístup k datům pokladny a logům
        private readonly Zoo zoo = zoo;

        private static PokladniPohybPrehledDto MapujPohyb(PokladniPohyb pohyb)
        {
            return new PokladniPohybPrehledDto
            {
                TypPohybu = pohyb.TypPohybu,
                TypVstupenky = pohyb.TypVstupenky,
                PocetKusu = pohyb.PocetKusu,
                PocetDospelych = pohyb.PocetDospelych,
                PocetDeti = pohyb.PocetDeti,
                Castka = pohyb.Castka,
                DatumCas = pohyb.DatumCas,
                CislaVstupenek = [.. pohyb.CislaVstupenek],
                PopisPohybu = pohyb.Popis()
            };
        }

        /// <summary>
        /// Vrací aktuálně platný ceník vstupenek.
        /// </summary>
        public CenikDto ZiskejCenik()
        {
            var cenik = zoo.Pokladna.Cenik;

            return new CenikDto
            {
                CenaDetska = cenik.CenaDetska,
                CenaDospela = cenik.CenaDospela,
                CenaZTP = cenik.CenaZTP,
                CenaDuchodce = cenik.CenaDuchodce,
                SlevaRodinaProcenta = cenik.SlevaRodinaProcenta,
                SlevaSkupinaProcenta = cenik.SlevaSkupinaProcenta
            };
        }

        /// <summary>
        /// Vrací kompletní seznam všech pokladních pohybů (prodejů i storn).
        /// </summary>
        public List<PokladniPohybPrehledDto> ZiskejVsechnyPohyby()
        {
            return [.. zoo.Pokladna.PokladniPohyby.Select(MapujPohyb)];
        }

        /// <summary>
        /// Vrací pokladní pohyby za aktuální kalendářní den (podklad pro denní uzávěrku).
        /// </summary>
        public List<PokladniPohybPrehledDto> ZiskejDnesniPohyby()
        {
            return [.. zoo.Pokladna.PokladniPohyby
                .Where(p => p.DatumCas.Date == DateTime.Today)
                .Select(MapujPohyb)];
        }

        /// <summary>
        /// Provede výpočet ceny, vytvoří pohyb a bezpečně jej uloží přes transakci.
        /// </summary>
        /// <exception cref="ArgumentException">Počet kusů je menší než 1.</exception>
        /// <returns>Výsledek s vytvořeným prodejním pohybem a čísly prodaných vstupenek; při neúspěchu obsahuje důvod.</returns>
        public VysledekOperace<PokladniPohybPrehledDto> ProdatVstupenku(ProdejVstupenkyDto dto)
        {
            if (dto.PocetKusu < 1)
                throw new ArgumentException("Počet kusů musí být alespoň 1.");

            TypVstupenky typ = dto.Typ;

            // Výpočet jednotkové ceny podle ceníku a věkového složení
            decimal jednotkovaCena = VypocetCenyVstupenky.Vypocitej(typ, zoo.Pokladna.Cenik, dto.PocetDospelych, dto.PocetDeti);

            // U jednorázových typů násobíme počtem kusů, u rodinných/skupinových platí částka za celek
            decimal celkovaCastka = typ is TypVstupenky.Detska or TypVstupenky.Dospela or TypVstupenky.ZTP or TypVstupenky.Duchodce
                ? jednotkovaCena * dto.PocetKusu
                : jednotkovaCena;

            // Každá vstupenka dostane vlastní unikátní číslo (rodinná a skupinová vstupenka je jeden kus)
            var konfigurace = zoo.Pokladna.CisloKonfigurace;
            long puvodniPoradi = konfigurace.PosledniPoradi;
            List<string> cislaVstupenek = [.. Enumerable.Range(0, dto.PocetKusu).Select(_ => konfigurace.DalsiCislo())];

            // Vytvoření nové položky pokladního pohybu
            var pohyb = new PokladniPohyb(
                PokladniTypPohybu.Prodej, typ, dto.PocetKusu, dto.PocetDospelych, dto.PocetDeti,
                celkovaCastka, DateTime.Now, cislaVstupenek);

            // Provedení zápisu do paměti a uložení na disk s automatickým rollbackem při chybě
            var vysledek = Transakce.ProvedSUlozenim(
                akce: () => zoo.Pokladna.PokladniPohyby.Add(pohyb),
                rollback: () =>
                {
                    zoo.Pokladna.PokladniPohyby.Remove(pohyb);
                    konfigurace.PosledniPoradi = puvodniPoradi;
                },
                ulozeni: () =>
                {
                    // Nejdřív číselná řada (při selhání vznikne jen mezera, nikdy duplicita), potom pohyby
                    zoo.Pokladna.UlozCisloKonfiguraci();
                    zoo.Pokladna.UlozPokladnu();
                },
                popisOperace: "prodej vstupenky");

            if (!vysledek.Uspech)
                return VysledekOperace<PokladniPohybPrehledDto>.Selhani(vysledek.Chyba);

            // Zápis záznamu o prodeji do auditního logu
            zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                "Pokladna", TypAkce.Pridano, pohyb.Popis(),
                novaHodnota: $"{celkovaCastka:0.##} Kč"));

            return VysledekOperace<PokladniPohybPrehledDto>.Ok(MapujPohyb(pohyb));
        }

        /// <summary>
        /// Stornuje jednu vstupenku podle jejího unikátního čísla.
        /// </summary>
        /// <returns>Výsledek s vytvořeným storno pohybem; při neúspěchu (vstupenka nenalezena, už stornována, selhání uložení) obsahuje důvod.</returns>
        public VysledekOperace<PokladniPohybPrehledDto> StornovatVstupenku(string cisloVstupenky)
        {
            string hledane = cisloVstupenky.Trim();

            var prodej = zoo.Pokladna.PokladniPohyby
                .FirstOrDefault(p => p.TypPohybu == PokladniTypPohybu.Prodej
                    && p.CislaVstupenek.Contains(hledane, StringComparer.OrdinalIgnoreCase));

            if (prodej == null)
                return VysledekOperace<PokladniPohybPrehledDto>.Selhani($"Vstupenka {hledane} nebyla v prodejích nalezena.");

            bool jizStornovana = zoo.Pokladna.PokladniPohyby
                .Any(p => p.TypPohybu == PokladniTypPohybu.Storno
                    && p.CislaVstupenek.Contains(hledane, StringComparer.OrdinalIgnoreCase));

            if (jizStornovana)
                return VysledekOperace<PokladniPohybPrehledDto>.Selhani($"Vstupenka {hledane} už byla stornována.");

            // Číslo přesně tak, jak je uloženo v evidenci prodejů
            string evidovaneCislo = prodej.CislaVstupenek
                .First(c => string.Equals(c, hledane, StringComparison.OrdinalIgnoreCase));

            // Částka jedné vstupenky (u rodinné a skupinové vstupenky je to celá částka prodeje)
            decimal castkaVstupenky = prodej.Castka / prodej.CislaVstupenek.Count;

            // Storno pohyb jedné vstupenky
            var storno = new PokladniPohyb(
                PokladniTypPohybu.Storno, prodej.TypVstupenky,
                1, prodej.PocetDospelych, prodej.PocetDeti,
                castkaVstupenky, DateTime.Now, [evidovaneCislo]);

            // Transakční uložení storno záznamu
            var vysledek = Transakce.ProvedSUlozenim(
                akce: () => zoo.Pokladna.PokladniPohyby.Add(storno),
                rollback: () => zoo.Pokladna.PokladniPohyby.Remove(storno),
                ulozeni: zoo.Pokladna.UlozPokladnu,
                popisOperace: "storno vstupenky");

            if (!vysledek.Uspech)
                return VysledekOperace<PokladniPohybPrehledDto>.Selhani(vysledek.Chyba);

            // Auditování stornované transakce
            zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                "Pokladna", TypAkce.Pridano, $"Storno: {storno.Popis()}",
                puvodniHodnota: $"{storno.Castka:0.##} Kč"));

            return VysledekOperace<PokladniPohybPrehledDto>.Ok(MapujPohyb(storno));
        }

        /// <summary>
        /// Aktualizuje nastavení ceníku a zaznamená případné změny cen do auditu.
        /// </summary>
        /// <returns>Výsledek operace; při neúspěchu (selhání uložení) obsahuje důvod a ceník zůstane beze změny.</returns>
        public VysledekOperace UpravCenik(CenikDto dto)
        {
            var cenik = zoo.Pokladna.Cenik;

            // Uchování původních cen pro rollback a vyhodnocení změn v logu
            decimal puvodniDetska = cenik.CenaDetska;
            decimal puvodniDospela = cenik.CenaDospela;
            decimal puvodniZTP = cenik.CenaZTP;
            decimal puvodniDuchodce = cenik.CenaDuchodce;
            decimal puvodniSlevaRodina = cenik.SlevaRodinaProcenta;
            decimal puvodniSlevaSkupina = cenik.SlevaSkupinaProcenta;

            var vysledek = Transakce.ProvedSUlozenim(
                akce: () =>
                {
                    cenik.CenaDetska = dto.CenaDetska;
                    cenik.CenaDospela = dto.CenaDospela;
                    cenik.CenaZTP = dto.CenaZTP;
                    cenik.CenaDuchodce = dto.CenaDuchodce;
                    cenik.SlevaRodinaProcenta = dto.SlevaRodinaProcenta;
                    cenik.SlevaSkupinaProcenta = dto.SlevaSkupinaProcenta;
                },
                rollback: () =>
                {
                    cenik.CenaDetska = puvodniDetska;
                    cenik.CenaDospela = puvodniDospela;
                    cenik.CenaZTP = puvodniZTP;
                    cenik.CenaDuchodce = puvodniDuchodce;
                    cenik.SlevaRodinaProcenta = puvodniSlevaRodina;
                    cenik.SlevaSkupinaProcenta = puvodniSlevaSkupina;
                },
                ulozeni: zoo.Pokladna.UlozCenik,
                popisOperace: "úprava ceníku");

            if (!vysledek.Uspech)
                return vysledek;

            // Kontrola a případný zápis změněných položek do auditu
            ZapisZmenuCeniku("cena dětské", puvodniDetska, cenik.CenaDetska);
            ZapisZmenuCeniku("cena dospělé", puvodniDospela, cenik.CenaDospela);
            ZapisZmenuCeniku("cena ZTP", puvodniZTP, cenik.CenaZTP);
            ZapisZmenuCeniku("cena důchodce", puvodniDuchodce, cenik.CenaDuchodce);
            ZapisZmenuCeniku("sleva rodina %", puvodniSlevaRodina, cenik.SlevaRodinaProcenta);
            ZapisZmenuCeniku("sleva skupina %", puvodniSlevaSkupina, cenik.SlevaSkupinaProcenta);

            return vysledek;
        }

        /// <summary>
        /// Pomocná metoda pro porovnání původní a nové ceny a zapsání do auditu.
        /// </summary>
        private void ZapisZmenuCeniku(string popisPolozky, decimal puvodni, decimal nova)
        {
            if (puvodni != nova)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Pokladna – Ceník", TypAkce.Upraveno, popisPolozky,
                    puvodni.ToString("0.##"), nova.ToString("0.##")));
            }
        }
    }
}
