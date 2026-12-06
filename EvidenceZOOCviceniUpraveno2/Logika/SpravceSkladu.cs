using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;
using EvidenceZOOCviceniUpraveno2.DTO.SkladDTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Enumy;
using PohybHelper;

namespace EvidenceZOOCviceniUpraveno2.Logika
{
    /// <summary>
    /// Spravuje skladové zásoby, naskladnění, vyskladnění a sledování minimálních stavů.
    /// Neobsahuje žádný vstup ani výstup do konzole. Položka je ve skladu jednoznačně určena unikátním číslem.
    /// </summary>
    class SpravceSkladu
    {
        private readonly Zoo zoo;

        public SpravceSkladu(Zoo zoo)
        {
            this.zoo = zoo;
        }

        private static SkladPolozkaPrehledDto MapujPolozku(SkladovaPolozka polozka)
        {
            return new SkladPolozkaPrehledDto
            {
                Cislo = polozka.Cislo,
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
                CisloPolozky = pohyb.CisloPolozky,
                NazevPolozky = pohyb.NazevPolozky,
                TypPohybu = pohyb.TypPohybu,
                Mnozstvi = pohyb.Mnozstvi,
                DatumCas = pohyb.DatumCas,
                PopisPohybu = pohyb.Popis()
            };
        }

        private SkladovaPolozka? NajdiPolozkuPodleCisla(string cislo)
        {
            return zoo.Sklad.Sklad.FirstOrDefault(
                p => string.Equals(p.Cislo, cislo, StringComparison.OrdinalIgnoreCase));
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
        /// Vrátí aktuální stav položky podle čísla, nebo null, pokud taková položka neexistuje.
        /// </summary>
        public SkladPolozkaPrehledDto? NajdiPolozku(string cislo)
        {
            var polozka = NajdiPolozkuPodleCisla(cislo);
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
        /// <returns>Výsledek operace; při neúspěchu obsahuje důvod.</returns>
        public VysledekOperace Pridat(NovaSkladPolozkaDto dto)
        {
            var konfigurace = zoo.Sklad.CisloKonfigurace;
            long puvodniCislo = konfigurace.PosledniCislo;

            // Vydání unikátního čísla (číslo, které už ve skladu existuje, se přeskočí)
            string cislo;
            do
            {
                cislo = konfigurace.DalsiCislo();
            }
            while (NajdiPolozkuPodleCisla(cislo) != null);

            var novaPolozka = new SkladovaPolozka(cislo, dto.Nazev, dto.Kategorie, dto.Mnozstvi, dto.Jednotka, dto.MinimalniStav);

            // Bezpečné přidání do seznamu a uložení na disk
            var vysledek = Transakce.ProvedSUlozenim(
                akce: () => zoo.Sklad.Sklad.Add(novaPolozka),
                rollback: () =>
                {
                    zoo.Sklad.Sklad.Remove(novaPolozka);
                    konfigurace.PosledniCislo = puvodniCislo;
                },
                ulozeni: () =>
                {
                    // Nejdřív číselná řada (při selhání vznikne jen mezera, nikdy duplicita), potom sklad
                    zoo.Sklad.UlozCisloKonfiguraci();
                    zoo.Sklad.UlozSklad();
                },
                popisOperace: "přidání skladové položky");

            if (vysledek.Uspech)
            {
                // Auditní záznam o vytvoření položky
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Pridano, $"{novaPolozka.Nazev} ({novaPolozka.Cislo})",
                    novaHodnota: $"{novaPolozka.Mnozstvi:0.##} {novaPolozka.Jednotka}"));
            }

            return vysledek;
        }

        /// <summary>
        /// Zvýší stav vybrané položky a vytvoří záznam do historie skladových pohybů.
        /// </summary>
        /// <exception cref="ArgumentException">Množství k naskladnění není větší než 0.</exception>
        /// <returns>Výsledek operace; při neúspěchu obsahuje důvod.</returns>
        public VysledekOperace Naskladnit(string cislo, double pridat)
        {
            if (pridat <= 0)
                throw new ArgumentException("Množství k naskladnění musí být větší než 0.");

            var polozka = NajdiPolozkuPodleCisla(cislo);
            if (polozka == null)
                return VysledekOperace.Selhani($"Položka {cislo} nebyla nalezena.");

            double puvodniMnozstvi = polozka.Mnozstvi;
            var pohyb = new SkladovyPohyb(polozka.Cislo, polozka.Nazev, SkladovyTypPohybu.Naskladneni, pridat, DateTime.Now);

            // Úprava množství i vytvoření pohybové historie v rámci transakce
            var vysledek = Transakce.ProvedSUlozenim(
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

            if (vysledek.Uspech)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Upraveno, $"{polozka.Nazev} ({polozka.Cislo}) – naskladnění",
                    puvodniMnozstvi.ToString("0.##"), polozka.Mnozstvi.ToString("0.##")));
            }

            return vysledek;
        }

        /// <summary>
        /// Snižuje skladovou zásobu vybrané položky. Upozornění na pokles pod minimální stav
        /// si volající zjistí přes <see cref="NajdiPolozku"/> (vlastnost JeDochazejici).
        /// </summary>
        /// <exception cref="ArgumentException">Množství k vyskladnění není větší než 0.</exception>
        /// <returns>Výsledek operace; při neúspěchu obsahuje důvod.</returns>
        public VysledekOperace Vyskladnit(string cislo, double odebrat)
        {
            if (odebrat <= 0)
                throw new ArgumentException("Množství k vyskladnění musí být větší než 0.");

            var polozka = NajdiPolozkuPodleCisla(cislo);
            if (polozka == null)
                return VysledekOperace.Selhani($"Položka {cislo} nebyla nalezena.");

            // Validace dostatečného stavu na skladě
            if (odebrat > polozka.Mnozstvi)
                return VysledekOperace.Selhani("Nelze vyskladnit více, než je aktuálně na skladě.");

            double puvodniMnozstvi = polozka.Mnozstvi;
            var pohyb = new SkladovyPohyb(polozka.Cislo, polozka.Nazev, SkladovyTypPohybu.Vyskladneni, odebrat, DateTime.Now);

            var vysledek = Transakce.ProvedSUlozenim(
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

            if (vysledek.Uspech)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Upraveno, $"{polozka.Nazev} ({polozka.Cislo}) – vyskladnění",
                    puvodniMnozstvi.ToString("0.##"), polozka.Mnozstvi.ToString("0.##")));
            }

            return vysledek;
        }

        /// <summary>
        /// Odstraní položku ze skladu.
        /// </summary>
        /// <returns>Výsledek operace; při neúspěchu obsahuje důvod.</returns>
        public VysledekOperace Smazat(string cislo)
        {
            var polozka = NajdiPolozkuPodleCisla(cislo);
            if (polozka == null)
                return VysledekOperace.Selhani($"Položka {cislo} nebyla nalezena.");

            var vysledek = Transakce.ProvedSUlozenim(
                akce: () => zoo.Sklad.Sklad.Remove(polozka),
                rollback: () => zoo.Sklad.Sklad.Add(polozka),
                ulozeni: zoo.Sklad.UlozSklad,
                popisOperace: "smazání skladové položky");

            if (vysledek.Uspech)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Sklad", TypAkce.Smazano, $"{polozka.Nazev} ({polozka.Cislo})",
                    puvodniHodnota: $"{polozka.Mnozstvi:0.##} {polozka.Jednotka}"));
            }

            return vysledek;
        }

        /// <summary>
        /// Vrátí aktuální nastavení číslování skladových položek.
        /// </summary>
        public NastaveniCislovaniSkladuDto VratNastaveniCislovani()
        {
            var konfigurace = zoo.Sklad.CisloKonfigurace;

            return new NastaveniCislovaniSkladuDto
            {
                Prefix = konfigurace.Prefix,
                PocetCislic = konfigurace.PocetCislic,
                PosledniCislo = konfigurace.PosledniCislo
            };
        }

        /// <summary>
        /// Vrátí ukázku dalšího vydaného čísla položky podle aktuálního nastavení.
        /// </summary>
        public string UkazkaDalsihoCisla()
        {
            return zoo.Sklad.CisloKonfigurace.UkazkaDalsihoCisla();
        }

        /// <summary>
        /// Uloží nový formát čísel skladových položek a vrátí ukázku dalšího vydaného čísla.
        /// </summary>
        /// <exception cref="ArgumentException">Nastavení je mimo povolený rozsah.</exception>
        public string UlozNastaveniCislovani(NastaveniCislovaniSkladuDto dto)
        {
            if (dto.PocetCislic is < 1 or > 20)
                throw new ArgumentException("Počet číslic musí být v rozsahu 1 až 20.");

            if (dto.PosledniCislo < 0)
                throw new ArgumentException("Poslední vydané číslo nemůže být záporné.");

            var konfigurace = zoo.Sklad.CisloKonfigurace;

            // Změna a uložení řady pod datovým zámkem
            return DatovyZamek.Proved(() =>
            {
                konfigurace.Prefix = dto.Prefix ?? string.Empty;
                konfigurace.PocetCislic = dto.PocetCislic;
                konfigurace.PosledniCislo = dto.PosledniCislo;

                zoo.Sklad.UlozCisloKonfiguraci();
                DatovyZamek.OznamZmenu();

                return konfigurace.UkazkaDalsihoCisla();
            });
        }
    }
}
