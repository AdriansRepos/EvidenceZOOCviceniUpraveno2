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
        /// Vyfiltruje a vrátí pouze prodejní pohyby seřazené od nejnovějšího pro potřeby stornování.
        /// </summary>
        public List<PokladniPohybPrehledDto> ZiskejProdejeProStorno()
        {
            return [.. zoo.Pokladna.PokladniPohyby
                .Where(p => p.TypPohybu == PokladniTypPohybu.Prodej)
                .OrderByDescending(p => p.DatumCas)
                .Select(MapujPohyb)];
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
        /// <returns>Vytvořený prodejní pohyb, nebo null, pokud se uložení nezdařilo.</returns>
        public PokladniPohybPrehledDto? ProdatVstupenku(ProdejVstupenkyDto dto)
        {
            TypVstupenky typ = dto.Typ;

            // Výpočet jednotkové ceny podle ceníku a věkového složení
            decimal jednotkovaCena = VypocetCenyVstupenky.Vypocitej(typ, zoo.Pokladna.Cenik, dto.PocetDospelych, dto.PocetDeti);

            // U jednorázových typů násobíme počtem kusů, u rodinných/skupinových platí částka za celek
            decimal celkovaCastka = typ is TypVstupenky.Detska or TypVstupenky.Dospela or TypVstupenky.ZTP or TypVstupenky.Duchodce
                ? jednotkovaCena * dto.PocetKusu
                : jednotkovaCena;

            // Vytvoření nové položky pokladního pohybu
            var pohyb = new PokladniPohyb(
                PokladniTypPohybu.Prodej, typ, dto.PocetKusu, dto.PocetDospelych, dto.PocetDeti,
                celkovaCastka, DateTime.Now);

            // Provedení zápisu do paměti a uložení na disk s automatickým rollbackem při chybě
            bool uspech = Transakce.ProvedSUlozenim(
                akce: () => zoo.Pokladna.PokladniPohyby.Add(pohyb),
                rollback: () => zoo.Pokladna.PokladniPohyby.Remove(pohyb),
                ulozeni: zoo.Pokladna.UlozPokladnu,
                popisOperace: "prodej vstupenky");

            if (!uspech)
                return null;

            // Zápis záznamu o prodeji do auditního logu
            zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                "Pokladna", TypAkce.Pridano, pohyb.Popis(),
                novaHodnota: $"{celkovaCastka:0.##} Kč"));

            return MapujPohyb(pohyb);
        }

        /// <summary>
        /// Provede storno vybraného prodeje. Prodej se v evidenci hledá podle data a času prodeje.
        /// </summary>
        /// <exception cref="InvalidOperationException">Prodej ke stornování nebyl nalezen.</exception>
        /// <returns>Vytvořený storno pohyb, nebo null, pokud se uložení nezdařilo.</returns>
        public PokladniPohybPrehledDto? StornovatVstupenku(PokladniPohybPrehledDto prodej)
        {
            var puvodni = zoo.Pokladna.PokladniPohyby
                .FirstOrDefault(p => p.TypPohybu == PokladniTypPohybu.Prodej && p.DatumCas == prodej.DatumCas)
                ?? throw new InvalidOperationException("Prodej ke stornování nebyl nalezen.");

            // Vytvoření storno pohybu kopírujícího parametry původního prodeje
            var storno = new PokladniPohyb(
                PokladniTypPohybu.Storno, puvodni.TypVstupenky,
                puvodni.PocetKusu, puvodni.PocetDospelych, puvodni.PocetDeti,
                puvodni.Castka, DateTime.Now);

            // Transakční uložení storno záznamu
            bool uspech = Transakce.ProvedSUlozenim(
                akce: () => zoo.Pokladna.PokladniPohyby.Add(storno),
                rollback: () => zoo.Pokladna.PokladniPohyby.Remove(storno),
                ulozeni: zoo.Pokladna.UlozPokladnu,
                popisOperace: "storno vstupenky");

            if (!uspech)
                return null;

            // Auditování stornované transakce
            zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                "Pokladna", TypAkce.Pridano, $"Storno: {storno.Popis()}",
                puvodniHodnota: $"{storno.Castka:0.##} Kč"));

            return MapujPohyb(storno);
        }

        /// <summary>
        /// Aktualizuje nastavení ceníku a zaznamená případné změny cen do auditu.
        /// </summary>
        public void UpravCenik(CenikDto dto)
        {
            var cenik = zoo.Pokladna.Cenik;

            // Uchování původních cen pro vyhodnocení změn v logu
            decimal puvodniDetska = cenik.CenaDetska;
            decimal puvodniDospela = cenik.CenaDospela;
            decimal puvodniZTP = cenik.CenaZTP;
            decimal puvodniDuchodce = cenik.CenaDuchodce;
            decimal puvodniSlevaRodina = cenik.SlevaRodinaProcenta;
            decimal puvodniSlevaSkupina = cenik.SlevaSkupinaProcenta;

            // Nastavení nových hodnot
            cenik.CenaDetska = dto.CenaDetska;
            cenik.CenaDospela = dto.CenaDospela;
            cenik.CenaZTP = dto.CenaZTP;
            cenik.CenaDuchodce = dto.CenaDuchodce;
            cenik.SlevaRodinaProcenta = dto.SlevaRodinaProcenta;
            cenik.SlevaSkupinaProcenta = dto.SlevaSkupinaProcenta;

            // Uložení upraveného ceníku na disk
            zoo.Pokladna.UlozCenik();

            // Kontrola a případný zápis změněných položek do auditu
            ZapisZmenuCeniku("cena dětské", puvodniDetska, cenik.CenaDetska);
            ZapisZmenuCeniku("cena dospělé", puvodniDospela, cenik.CenaDospela);
            ZapisZmenuCeniku("cena ZTP", puvodniZTP, cenik.CenaZTP);
            ZapisZmenuCeniku("cena důchodce", puvodniDuchodce, cenik.CenaDuchodce);
            ZapisZmenuCeniku("sleva rodina %", puvodniSlevaRodina, cenik.SlevaRodinaProcenta);
            ZapisZmenuCeniku("sleva skupina %", puvodniSlevaSkupina, cenik.SlevaSkupinaProcenta);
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
