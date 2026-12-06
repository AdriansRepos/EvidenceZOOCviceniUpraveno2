using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;
using EvidenceZOOCviceniUpraveno2.DTO.ZamestnanciDTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Enumy;

namespace EvidenceZOOCviceniUpraveno2.Logika
{
    /// <summary>
    /// Zajišťuje správu evidovaných zaměstnanců, vytváření personalistiky a nastavení číselníku.
    /// </summary>
    class SpravceZamestnancu
    {
        private readonly Zoo zoo;

        public SpravceZamestnancu(Zoo zoo)
        {
            this.zoo = zoo;
        }

        /// <summary>
        /// Zadá nového zaměstnance a vytvoří mu osobní složku.
        /// </summary>
        /// <returns>Výsledek operace; při neúspěchu obsahuje důvod.</returns>
        public VysledekOperace Pridat(ZamestnanecVytvoreniDto dto)
        {
            var konfigurace = zoo.Zamestnanci.CisloKonfigurace;
            long puvodniPosledniCislo = konfigurace.PosledniCislo;
            string osobniCislo = konfigurace.DalsiCislo();

            Zamestnanec novy = new(
                osobniCislo,
                dto.Jmeno,
                dto.Prijmeni,
                dto.DatumNarozeni,
                dto.RodneCislo,
                dto.Mzda,
                dto.PracovniPozice,
                dto.Mesto,
                dto.Ulice,
                dto.PSC,
                dto.Telefon,
                dto.Email,
                dto.RodinnyStav,
                dto.ZdravotniStav,
                dto.TypDokladu,
                dto.CisloDokladu,
                deti: [],
                partner: null);

            var vysledek = Transakce.ProvedSUlozenim(
                akce: () => zoo.Zamestnanci.Zamestnanci.Add(novy),
                rollback: () =>
                {
                    zoo.Zamestnanci.Zamestnanci.Remove(novy);
                    konfigurace.PosledniCislo = puvodniPosledniCislo;
                },
                ulozeni: () =>
                {
                    // Nejdřív číselná řada (při selhání vznikne jen mezera, nikdy duplicita), potom zaměstnanci
                    zoo.Zamestnanci.UlozCisloKonfiguraci();
                    zoo.Zamestnanci.Uloz();
                },
                popisOperace: "přidání zaměstnance");

            if (vysledek.Uspech)
            {
                zoo.Zamestnanci.VytvorSlozkuZamestnance(novy);

                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Zaměstnanci", TypAkce.Pridano, $"{novy.Jmeno} {novy.Prijmeni} ({novy.OsobniCislo})",
                    novaHodnota: $"mzda {novy.Mzda} Kč"));
            }

            return vysledek;
        }

        /// <summary>
        /// Metody pro práci s dítětem tak, aby se nenačítali hned, pokud není dítě zadáno.
        /// </summary>
        public VysledekOperace PridatDite(DiteVytvoreniDto dto)
        {
            var zam = zoo.Zamestnanci.Zamestnanci
                .FirstOrDefault(z => z.OsobniCislo == dto.OsobniCisloZamestnance);

            if (zam == null)
                return VysledekOperace.Selhani($"Zaměstnanec {dto.OsobniCisloZamestnance} nebyl nalezen.");

            Dite noveDite = new(
                dto.Jmeno,
                dto.Prijmeni,
                dto.DatumNarozeni,
                dto.RodneCislo,
                dto.JeDrzitelZtpP,
                dto.UplatnenBonus);

            return Transakce.ProvedSUlozenim(
                akce: () => zam.Deti.Add(noveDite),
                rollback: () => zam.Deti.Remove(noveDite),
                ulozeni: zoo.Zamestnanci.Uloz,
                popisOperace: "přidání dítěte");
        }

        public VysledekOperace UpravitDite(DiteUpravaDto dto)
        {
            var zam = zoo.Zamestnanci.Zamestnanci
                .FirstOrDefault(z => z.OsobniCislo == dto.OsobniCisloZamestnance);

            if (zam == null)
                return VysledekOperace.Selhani($"Zaměstnanec {dto.OsobniCisloZamestnance} nebyl nalezen.");

            var dite = zam.Deti
                .FirstOrDefault(d => d.RodneCislo == dto.PuvodniRodneCislo);

            if (dite == null)
                return VysledekOperace.Selhani($"Dítě s rodným číslem {dto.PuvodniRodneCislo} nebylo nalezeno.");

            string puvodniJmeno = dite.Jmeno;
            string puvodniPrijmeni = dite.Prijmeni;
            DateOnly puvodniDatumNarozeni = dite.DatumNarozeni;
            string puvodniRodneCislo = dite.RodneCislo;
            bool puvodniJeDrzitelZtpP = dite.JeDrzitelZtpP;
            bool puvodniUplatnenBonus = dite.UplatnenBonus;

            return Transakce.ProvedSUlozenim(
                akce: () =>
                {
                    dite.Jmeno = dto.Jmeno;
                    dite.Prijmeni = dto.Prijmeni;
                    dite.DatumNarozeni = dto.DatumNarozeni;
                    dite.RodneCislo = dto.RodneCislo;
                    dite.JeDrzitelZtpP = dto.JeDrzitelZtpP;
                    dite.UplatnenBonus = dto.UplatnenBonus;
                },
                rollback: () =>
                {
                    dite.Jmeno = puvodniJmeno;
                    dite.Prijmeni = puvodniPrijmeni;
                    dite.DatumNarozeni = puvodniDatumNarozeni;
                    dite.RodneCislo = puvodniRodneCislo;
                    dite.JeDrzitelZtpP = puvodniJeDrzitelZtpP;
                    dite.UplatnenBonus = puvodniUplatnenBonus;
                },
                ulozeni: zoo.Zamestnanci.Uloz,
                popisOperace: "úprava dítěte");
        }

        public VysledekOperace OdebratDite(string osobniCisloZamestnance, string rodneCisloDitete)
        {
            var zam = zoo.Zamestnanci.Zamestnanci
                .FirstOrDefault(z => z.OsobniCislo == osobniCisloZamestnance);

            if (zam == null)
                return VysledekOperace.Selhani($"Zaměstnanec {osobniCisloZamestnance} nebyl nalezen.");

            int index = zam.Deti.FindIndex(d => d.RodneCislo == rodneCisloDitete);
            if (index < 0)
                return VysledekOperace.Selhani($"Dítě s rodným číslem {rodneCisloDitete} nebylo nalezeno.");

            var dite = zam.Deti[index];

            return Transakce.ProvedSUlozenim(
                akce: () => zam.Deti.RemoveAt(index),
                rollback: () => zam.Deti.Insert(index, dite),
                ulozeni: zoo.Zamestnanci.Uloz,
                popisOperace: "odebrání dítěte");
        }

        /// <summary>
        /// Metody pro práci s údaji o partnerovi a daňových slevách.
        /// </summary>
        public VysledekOperace UlozitPartnera(PartnerUlozeniDto dto)
        {
            var zam = zoo.Zamestnanci.Zamestnanci
                .FirstOrDefault(z => z.OsobniCislo == dto.OsobniCisloZamestnance);

            if (zam == null)
                return VysledekOperace.Selhani($"Zaměstnanec {dto.OsobniCisloZamestnance} nebyl nalezen.");

            var puvodniPartner = zam.Partner;
            var novyPartner = new Partner(
                dto.Jmeno,
                dto.Prijmeni,
                dto.RodneCislo,
                dto.JeDrzitelZtpP,
                dto.PecujeODiteDo3Let,
                dto.PrijemDo68Tisic,
                dto.UplatnitSlevu);

            return Transakce.ProvedSUlozenim(
                akce: () => zam.Partner = novyPartner,
                rollback: () => zam.Partner = puvodniPartner,
                ulozeni: zoo.Zamestnanci.Uloz,
                popisOperace: "uložení partnera");
        }

        public VysledekOperace OdebratPartnera(string osobniCisloZamestnance)
        {
            var zam = zoo.Zamestnanci.Zamestnanci
                .FirstOrDefault(z => z.OsobniCislo == osobniCisloZamestnance);

            if (zam == null)
                return VysledekOperace.Selhani($"Zaměstnanec {osobniCisloZamestnance} nebyl nalezen.");

            if (zam.Partner == null)
                return VysledekOperace.Selhani("Zaměstnanec nemá evidovaného partnera.");

            var puvodniPartner = zam.Partner;

            return Transakce.ProvedSUlozenim(
                akce: () => zam.Partner = null,
                rollback: () => zam.Partner = puvodniPartner,
                ulozeni: zoo.Zamestnanci.Uloz,
                popisOperace: "odebrání partnera");
        }

        /// <summary>
        /// Umožňuje modifikaci libovolných osobních a mzdových údajů vybraného zaměstnance.
        /// </summary>
        public VysledekOperace Upravit(ZamestnanecUpravaDto dto)
        {
            var zam = zoo.Zamestnanci.Zamestnanci
                .FirstOrDefault(z => z.OsobniCislo == dto.OsobniCislo);

            if (zam == null)
                return VysledekOperace.Selhani($"Zaměstnanec {dto.OsobniCislo} nebyl nalezen.");

            string puvodniJmeno = zam.Jmeno;
            string puvodniPrijmeni = zam.Prijmeni;
            string puvodniPracovniPozice = zam.PracovniPozice;
            DateOnly puvodniDatumNarozeni = zam.DatumNarozeni;
            string puvodniRodneCislo = zam.RodneCislo;
            int puvodniMzda = zam.Mzda;
            string puvodniMesto = zam.Mesto;
            string puvodniUlice = zam.Ulice;
            string puvodniPSC = zam.PSC;
            string puvodniTelefon = zam.Telefon;
            string puvodniEmail = zam.Email;
            RodinnyStav puvodniRodinnyStav = zam.RodinnyStav;
            ZdravotniStav puvodniZdravotniStav = zam.ZdravotniStav;
            string puvodniTypDokladu = zam.TypDokladu;
            string puvodniCisloDokladu = zam.CisloDokladu;

            var vysledek = Transakce.ProvedSUlozenim(
                akce: () =>
                {
                    zam.Jmeno = dto.Jmeno;
                    zam.Prijmeni = dto.Prijmeni;
                    zam.PracovniPozice = dto.PracovniPozice;
                    zam.DatumNarozeni = dto.DatumNarozeni;
                    zam.RodneCislo = dto.RodneCislo;
                    zam.Mzda = dto.Mzda;
                    zam.Mesto = dto.Mesto;
                    zam.Ulice = dto.Ulice;
                    zam.PSC = dto.PSC;
                    zam.Telefon = dto.Telefon;
                    zam.Email = dto.Email;
                    zam.RodinnyStav = dto.RodinnyStav;
                    zam.ZdravotniStav = dto.ZdravotniStav;
                    zam.TypDokladu = dto.TypDokladu;
                    zam.CisloDokladu = dto.CisloDokladu;
                },
                rollback: () =>
                {
                    zam.Jmeno = puvodniJmeno;
                    zam.Prijmeni = puvodniPrijmeni;
                    zam.PracovniPozice = puvodniPracovniPozice;
                    zam.DatumNarozeni = puvodniDatumNarozeni;
                    zam.RodneCislo = puvodniRodneCislo;
                    zam.Mzda = puvodniMzda;
                    zam.Mesto = puvodniMesto;
                    zam.Ulice = puvodniUlice;
                    zam.PSC = puvodniPSC;
                    zam.Telefon = puvodniTelefon;
                    zam.Email = puvodniEmail;
                    zam.RodinnyStav = puvodniRodinnyStav;
                    zam.ZdravotniStav = puvodniZdravotniStav;
                    zam.TypDokladu = puvodniTypDokladu;
                    zam.CisloDokladu = puvodniCisloDokladu;
                },
                ulozeni: zoo.Zamestnanci.Uloz,
                popisOperace: "úprava zaměstnance");

            if (!vysledek.Uspech)
                return vysledek;

            if (zam.Prijmeni != puvodniPrijmeni)
                zoo.Zamestnanci.PrejmenovatSlozkuZamestnance(zam, puvodniPrijmeni);

            if (zam.Mzda != puvodniMzda)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Zaměstnanci", TypAkce.Upraveno, $"{zam.Jmeno} {zam.Prijmeni} – mzda",
                    puvodniMzda.ToString(), zam.Mzda.ToString()));
            }

            return vysledek;
        }

        private static ZamestnanecPrehledDto MapujNaPrehledDto(Zamestnanec zam)
        {
            return new ZamestnanecPrehledDto
            {
                OsobniCislo = zam.OsobniCislo,
                Jmeno = zam.Jmeno,
                Prijmeni = zam.Prijmeni,
                DatumNarozeni = zam.DatumNarozeni,
                RodneCislo = zam.RodneCislo,
                Mzda = zam.Mzda,
                PracovniPozice = zam.PracovniPozice,
                Mesto = zam.Mesto,
                Ulice = zam.Ulice,
                PSC = zam.PSC,
                Telefon = zam.Telefon,
                Email = zam.Email,
                RodinnyStav = zam.RodinnyStav,
                ZdravotniStav = zam.ZdravotniStav,
                TypDokladu = zam.TypDokladu,
                CisloDokladu = zam.CisloDokladu,
                Deti = [.. zam.Deti.Select(d => new DitePrehledDto
                {
                    Jmeno = d.Jmeno,
                    Prijmeni = d.Prijmeni,
                    DatumNarozeni = d.DatumNarozeni,
                    RodneCislo = d.RodneCislo,
                    JeDrzitelZtpP = d.JeDrzitelZtpP,
                    UplatnenBonus = d.UplatnenBonus
                })],
                Partner = zam.Partner == null
                    ? null
                    : new PartnerPrehledDto
                    {
                        Jmeno = zam.Partner.Jmeno,
                        Prijmeni = zam.Partner.Prijmeni,
                        RodneCislo = zam.Partner.RodneCislo,
                        JeDrzitelZtpP = zam.Partner.JeDrzitelZtpP,
                        PecujeODiteDo3Let = zam.Partner.PecujeODiteDo3Let,
                        PrijemDo68Tisic = zam.Partner.PrijemDo68Tisic,
                        UplatnitSlevu = zam.Partner.UplatnitSlevu
                    }
            };
        }

        /// <summary>
        /// Vrátí přehled všech evidovaných zaměstnanců.
        /// </summary>
        public List<ZamestnanecPrehledDto> VratPrehled()
        {
            return [.. zoo.Zamestnanci.Zamestnanci.Select(MapujNaPrehledDto)];
        }

        /// <summary>
        /// Vyhledá zaměstnance podle shody v příjmení bez ohledu na velikost písmen.
        /// </summary>
        public List<ZamestnanecPrehledDto> Vyhledat(string hledanePrijmeni)
        {
            if (string.IsNullOrWhiteSpace(hledanePrijmeni))
                return [];

            string hledany = hledanePrijmeni.Trim();

            return [.. zoo.Zamestnanci.Zamestnanci
                .Where(z => z.Prijmeni.Contains(hledany, StringComparison.CurrentCultureIgnoreCase))
                .Select(MapujNaPrehledDto)];
        }

        /// <summary>
        /// Odstraní zaměstnance podle osobního čísla z evidence v paměti i z disku.
        /// </summary>
        public VysledekOperace Smazat(string osobniCislo)
        {
            var zam = zoo.Zamestnanci.Zamestnanci
                .FirstOrDefault(z => z.OsobniCislo == osobniCislo);

            if (zam == null)
                return VysledekOperace.Selhani($"Zaměstnanec {osobniCislo} nebyl nalezen.");

            var vysledek = Transakce.ProvedSUlozenim(
                akce: () => zoo.Zamestnanci.Zamestnanci.Remove(zam),
                rollback: () => zoo.Zamestnanci.Zamestnanci.Add(zam),
                ulozeni: zoo.Zamestnanci.Uloz,
                popisOperace: "smazání zaměstnance");

            if (vysledek.Uspech)
            {
                zoo.Logy.ZapisAudit(AuditZaznam.Vytvor(
                    "Zaměstnanci", TypAkce.Smazano, $"{zam.Jmeno} {zam.Prijmeni}",
                    puvodniHodnota: $"mzda {zam.Mzda} Kč"));
            }

            return vysledek;
        }

        /// <summary>
        /// Vrátí aktuální nastavení číslování zaměstnanců.
        /// </summary>
        public NastaveniCislovaniZamestnancuDto VratNastaveniCislovani()
        {
            var konfigurace = zoo.Zamestnanci.CisloKonfigurace;

            return new NastaveniCislovaniZamestnancuDto
            {
                Prefix = konfigurace.Prefix,
                PocetCislic = konfigurace.PocetCislic,
                PosledniCislo = konfigurace.PosledniCislo
            };
        }

        /// <summary>
        /// Vrátí ukázku dalšího vydaného osobního čísla podle aktuálního nastavení.
        /// </summary>
        public string UkazkaDalsihoCisla()
        {
            return zoo.Zamestnanci.CisloKonfigurace.UkazkaDalsihoCisla();
        }

        /// <summary>
        /// Uloží nový formát osobního čísla a vrátí ukázku dalšího vydaného čísla.
        /// </summary>
        public string UlozNastaveniCislovani(NastaveniCislovaniZamestnancuDto dto)
        {
            if (dto.PocetCislic is < 1 or > 20)
                throw new ArgumentOutOfRangeException(nameof(dto), "Počet číslic musí být v rozsahu 1 až 20.");

            if (dto.PosledniCislo < 0)
                throw new ArgumentOutOfRangeException(nameof(dto), "Poslední vydané číslo nemůže být záporné.");

            var konfigurace = zoo.Zamestnanci.CisloKonfigurace;

            // Změna a uložení řady pod datovým zámkem
            return DatovyZamek.Proved(() =>
            {
                konfigurace.Prefix = dto.Prefix ?? string.Empty;
                konfigurace.PocetCislic = dto.PocetCislic;
                konfigurace.PosledniCislo = dto.PosledniCislo;

                zoo.Zamestnanci.UlozCisloKonfiguraci();
                DatovyZamek.OznamZmenu();

                return konfigurace.UkazkaDalsihoCisla();
            });
        }
    }
}