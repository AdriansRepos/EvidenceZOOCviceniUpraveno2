using EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Enumy;
using PohybHelper;

namespace EvidenceZOOCviceniUpraveno2.Logika
{
    /// <summary>
    /// Spravuje skladové zásoby, naskladnění, vyskladnění a sledování minimálních stavů.
    /// Neobsahuje žádný vstup ani výstup do konzole. Položka je ve skladu jednoznačně určena názvem.
    /// </summary>
    class SpravceSkladu(Zoo zoo)
    {
        private readonly Zoo zoo = zoo;

        private static SkladPolozkaPrehledDto MapujPolozku(SkladovaPolozka polozka)
        {
            return new SkladPolozkaPrehledDto
            {
                Nazev = polozka.Nazev,
                Kategorie = polozka.Kategorie,
                Mnozstvi = polozka.Mnozstvi,
                Jednotka = polozka.Jednotka,
                MinimalniStav = polozka.MinimalniStav,
                JeDochazejici = polozka.JeDochazejici
            };
        }

        private static SkladovyPohybPrehledDto MapujPohyb(SkladovyPohyb pohyb)
        {
            return new SkladovyPohybPrehledDto
            {
                NazevPolozky = pohyb.NazevPolozky,
                TypPohybu = pohyb.TypPohybu,
                Mnozstvi = pohyb.Mnozstvi,
                DatumCas = pohyb.DatumCas,
                PopisPohybu = pohyb.Popis()
            };
        }

        private SkladovaPolozka? NajdiPolozkuPodleNazvu(string nazev)
        {
            return zoo.Sklad.Sklad.FirstOrDefault(
                p => string.Equals(p.Nazev, nazev, StringComparison.CurrentCultureIgnoreCase));
        }

        /// <summary>
        /// Vrátí přehled všech položek na skladě.
        /// </summary>
        public List<SkladPolozkaPrehledDto> ZiskejPrehled()
        {
            return [.. zoo.Sklad.Sklad.Select(MapujPolozku)];
        }

        /// <summary>
        /// Vrátí pouze ty položky, jejichž aktuální množství je nižší nebo rovno minimálnímu stavu.
        /// </summary>
        public List<SkladPolozkaPrehledDto> ZiskejDochazejici()
        {
            return [.. zoo.Sklad.Sklad.Where(p => p.JeDochazejici).Select(MapujPolozku)];
        }

        /// <summary>
        /// Vrátí aktuální stav položky podle názvu, nebo null, pokud taková položka neexistuje.
        /// </summary>
        public SkladPolozkaPrehledDto? NajdiPolozku(string nazev)
        {
            var polozka = NajdiPolozkuPodleNazvu(nazev);
            return polozka == null ? null : MapujPolozku(polozka);
        }

        /// <summary>
        /// Vrátí historii všech skladových pohybů.
        /// </summary>
        public List<SkladovyPohybPrehledDto> ZiskejVsechnyPohyby()
        {
            return [.. zoo.Sklad.SkladovaHistorie.Select(MapujPohyb)];
        }

        /// <summary>
        /// Zadá do systému novou skladovou položku.
        /// </summary>
        /// <exception cref="InvalidOperationException">Položka se stejným názvem už ve skladu existuje.</exception>
        /// <returns>True, pokud byla položka přidána a uložena; jinak false.</returns>
        public bool Pridat(NovaSkladPolozkaDto dto)
        {
            var novaPolozka = new SkladovaPolozka(dto.Nazev, dto.Kategorie, dto.Mnozstvi, dto.Jednotka, dto.MinimalniStav);

            if (NajdiPolozkuPodleNazvu(novaPolozka.Nazev) != null)
                throw new InvalidOperationException($"Položka '{novaPolozka.Nazev}' už ve skladu existuje.");

            // Bezpečné přidání do seznamu a uložení na disk
            bool uspech = Transakce.ProvedSUlozenim(
                akce: () => zoo.Sklad.Sklad.Add(novaPolozka),
                rollback: () => zoo.Sklad.Sklad.Remove(novaPolozka),
                ulozeni: zoo.Sklad.UlozSklad,
                popisOperace: "přidání skladové položky");

            if (uspech)
            {
                // Auditní záznam o vytvoření položky
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Pridano, novaPolozka.Nazev,
                    novaHodnota: $"{novaPolozka.Mnozstvi:0.##} {novaPolozka.Jednotka}"));
            }

            return uspech;
        }

        /// <summary>
        /// Zvýší stav vybrané položky a vytvoří záznam do historie skladových pohybů.
        /// </summary>
        /// <exception cref="ArgumentException">Množství k naskladnění není větší než 0.</exception>
        /// <returns>True, pokud bylo naskladnění provedeno a uloženo; false, pokud položka neexistuje nebo se uložení nezdařilo.</returns>
        public bool Naskladnit(string nazev, double pridat)
        {
            if (pridat <= 0)
                throw new ArgumentException("Množství k naskladnění musí být větší než 0.");

            var polozka = NajdiPolozkuPodleNazvu(nazev);
            if (polozka == null)
                return false;

            double puvodniMnozstvi = polozka.Mnozstvi;
            var pohyb = new SkladovyPohyb(polozka.Nazev, SkladovyTypPohybu.Naskladneni, pridat, DateTime.Now);

            // Úprava množství i vytvoření pohybové historie v rámci transakce
            bool uspech = Transakce.ProvedSUlozenim(
                akce: () =>
                {
                    polozka.Mnozstvi += pridat;
                    zoo.Sklad.SkladovaHistorie.Add(pohyb);
                },
                rollback: () =>
                {
                    polozka.Mnozstvi = puvodniMnozstvi;
                    zoo.Sklad.SkladovaHistorie.Remove(pohyb);
                },
                ulozeni: zoo.Sklad.UlozSkladSHistorii,
                popisOperace: "naskladnění");

            if (uspech)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Upraveno, $"{polozka.Nazev} – naskladnění",
                    puvodniMnozstvi.ToString("0.##"), polozka.Mnozstvi.ToString("0.##")));
            }

            return uspech;
        }

        /// <summary>
        /// Snižuje skladovou zásobu vybrané položky. Upozornění na pokles pod minimální stav
        /// si volající zjistí přes <see cref="NajdiPolozku"/> (vlastnost JeDochazejici).
        /// </summary>
        /// <exception cref="ArgumentException">Množství k vyskladnění není větší než 0.</exception>
        /// <exception cref="InvalidOperationException">Na skladě není dostatek zásoby.</exception>
        /// <returns>True, pokud bylo vyskladnění provedeno a uloženo; false, pokud položka neexistuje nebo se uložení nezdařilo.</returns>
        public bool Vyskladnit(string nazev, double odebrat)
        {
            if (odebrat <= 0)
                throw new ArgumentException("Množství k vyskladnění musí být větší než 0.");

            var polozka = NajdiPolozkuPodleNazvu(nazev);
            if (polozka == null)
                return false;

            // Validace dostatečného stavu na skladě
            if (odebrat > polozka.Mnozstvi)
                throw new InvalidOperationException("Nelze vyskladnit více, než je aktuálně na skladě.");

            double puvodniMnozstvi = polozka.Mnozstvi;
            var pohyb = new SkladovyPohyb(polozka.Nazev, SkladovyTypPohybu.Vyskladneni, odebrat, DateTime.Now);

            bool uspech = Transakce.ProvedSUlozenim(
                akce: () =>
                {
                    polozka.Mnozstvi -= odebrat;
                    zoo.Sklad.SkladovaHistorie.Add(pohyb);
                },
                rollback: () =>
                {
                    polozka.Mnozstvi = puvodniMnozstvi;
                    zoo.Sklad.SkladovaHistorie.Remove(pohyb);
                },
                ulozeni: zoo.Sklad.UlozSkladSHistorii,
                popisOperace: "vyskladnění");

            if (uspech)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Upraveno, $"{polozka.Nazev} – vyskladnění",
                    puvodniMnozstvi.ToString("0.##"), polozka.Mnozstvi.ToString("0.##")));
            }

            return uspech;
        }

        /// <summary>
        /// Odstraní položku ze skladu.
        /// </summary>
        /// <returns>True, pokud byla položka odstraněna a změna uložena; false, pokud položka neexistuje nebo se uložení nezdařilo.</returns>
        public bool Smazat(string nazev)
        {
            var polozka = NajdiPolozkuPodleNazvu(nazev);
            if (polozka == null)
                return false;

            bool uspech = Transakce.ProvedSUlozenim(
                akce: () => zoo.Sklad.Sklad.Remove(polozka),
                rollback: () => zoo.Sklad.Sklad.Add(polozka),
                ulozeni: zoo.Sklad.UlozSklad,
                popisOperace: "smazání skladové položky");

            if (uspech)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Smazano, polozka.Nazev,
                    puvodniHodnota: $"{polozka.Mnozstvi:0.##} {polozka.Jednotka}"));
            }

            return uspech;
        }
    }
}
