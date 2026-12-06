using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;

namespace EvidenceZOOCviceniUpraveno2.Data.Repozitare
{
    /// <summary>
    /// Spravuje konfiguraci aplikace (config.ini), určuje kořenovou datovou složku,
    /// zajišťuje inicializaci adresářové struktury a správu externích záloh.
    /// </summary>
    class KonfiguraceRepository(string korenovaSlozka)
    {
        /// <summary>
        /// Cesta ke kořenové složce, ve které jsou uložena veškerá data aplikace.
        /// </summary>
        public string KorenovaSlozka { get; private set; } = korenovaSlozka;

        /// <summary>
        /// Absolutní cesta k adresáři určenému pro archivaci.
        /// </summary>
        public string ArchivSlozka => Path.Combine(KorenovaSlozka, "Archiv");

        /// <summary>
        /// Volitelná cesta k externímu adresáři pro provádění záloh.
        /// </summary>
        public string? ExterniZalohaSlozka
        {
            get => externiZalohaSlozka;
            private set => externiZalohaSlozka = value;
        }

        // Čte se i z vlákna automatické zálohy, proto volatile
        private volatile string? externiZalohaSlozka;

        /// <summary>
        /// Zda se má záloha provádět automaticky na pozadí (výchozí je zapnuto).
        /// </summary>
        public bool AutomatickaZalohaZapnuta => automatickaZalohaZapnuta;

        private volatile bool automatickaZalohaZapnuta = true;

        /// <summary>
        /// Cesta k nouzovému adresáři záloh umístěnému v LocalAppData uživatele.
        /// </summary>
        public static string NouzovaZalohaSlozka =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EvidenceZOOCviceniUpraveno2", "NouzovaZaloha");

        /// <summary>
        /// Cesta k hlavnímu konfiguračnímu souboru config.ini v AppData.
        /// </summary>
        private static readonly string KonfigSoubor =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "EvidenceZOOCviceniUpraveno2", "config.ini");

        /// <summary>
        /// Cesta ke konfiguračnímu souboru config.ini (pro zobrazení uživateli).
        /// </summary>
        public static string CestaKonfigSouboru => KonfigSoubor;

        /// <summary>
        /// Načte uloženou cestu ke kořenové datové složce z config.ini.
        /// </summary>
        /// <returns>Uložená cesta, nebo null, pokud konfigurace ještě neexistuje (první spuštění).</returns>
        public static string? NactiUlozenouKorenovouSlozku()
        {
            // Zajištění existence adresáře pro uložení konfiguračního souboru
            Directory.CreateDirectory(Path.GetDirectoryName(KonfigSoubor)!);

            if (!File.Exists(KonfigSoubor))
                return null;

            var hodnoty = NactiKlicoveHodnoty();

            return hodnoty.TryGetValue("korenovaSlozka", out var ulozena) && !string.IsNullOrWhiteSpace(ulozena)
                ? ulozena
                : null;
        }

        /// <summary>
        /// Pokud v zadané složce existuje záloha konfigurace, obnoví z ní config.ini
        /// a vytvoří adresářovou strukturu.
        /// </summary>
        /// <returns>True, pokud byla konfigurace obnovena ze zálohy; jinak false.</returns>
        public static bool ObnovKonfiguraciZeZalohy(string korenovaSlozka)
        {
            string zalohaKonfigu = ZalohaKonfigu(korenovaSlozka);

            if (!File.Exists(zalohaKonfigu))
                return false;

            // Obnovení konfigurace ze zálohy v datové složce
            File.Copy(zalohaKonfigu, KonfigSoubor, overwrite: true);
            VytvorStrukturuSlozek(korenovaSlozka);

            return true;
        }

        /// <summary>
        /// Uloží novou kořenovou datovou složku do config.ini a vytvoří v ní adresářovou strukturu.
        /// </summary>
        public static void UlozKorenovouSlozku(string korenovaSlozka)
        {
            VytvorStrukturuSlozek(korenovaSlozka);
            ZapisKonfigSoubor([$"korenovaSlozka={korenovaSlozka}"], korenovaSlozka);
        }

        /// <summary>
        /// Vytvoří kompletní adresářovou strukturu pro data a jejich
        /// zálohy uvnitř zadané kořenové složky.
        /// </summary>
        public static void VytvorStrukturuSlozek(string korenovaSlozka)
        {
            // Názvy základních podsložek pro moduly aplikace
            string[] podslozky =
            [
                "Zamestnanci",
                "Zvirata",
                "Sklad",
                "Log",
                Path.Combine("Ucetnictvi", "Pokladna")
            ];

            // Vytvoření adresářové struktury pro data i zálohy
            foreach (string zaklad in new[] { "Data", "Zalohy" })
                foreach (string podslozka in podslozky)
                    Directory.CreateDirectory(Path.Combine(korenovaSlozka, zaklad, podslozka));

            // Vytvoření samostatné složky pro archiv
            Directory.CreateDirectory(Path.Combine(korenovaSlozka, "Archiv"));
        }

        /// <summary>
        /// Přečte konfigurační soubor config.ini a vrátí obsažené klíče a hodnoty jako slovník.
        /// Během čtení ignoruje prázdné řádky a komentáře.
        /// </summary>

        public static Dictionary<string, string> NactiKlicoveHodnoty()
        {
            var hodnoty = new Dictionary<string, string>();

            if (!File.Exists(KonfigSoubor))
                return hodnoty;

            // Procházení konfiguračního souboru řádek po řádku
            foreach (string radek in File.ReadAllLines(KonfigSoubor))
            {
                string upraven = radek.Trim();
                // Přeskakování prázdných řádků a komentářů začínajících # nebo ;
                if (upraven.Length == 0 || upraven.StartsWith("#") || upraven.StartsWith(";"))
                    continue;

                int idx = upraven.IndexOf('=');
                if (idx <= 0) continue;

                // Rozdělení řádku na klíč a hodnotu podle prvního znaku '='
                string klic = upraven[..idx].Trim();
                string hodnota = upraven[(idx + 1)..].Trim();
                hodnoty[klic] = hodnota;
            }

            return hodnoty;
        }

        /// <summary>
        /// Bezpečně zapíše řádky do souboru config.ini pomocí dočasného souboru a vytvoří jeho zálohu v datové složce.
        /// </summary>

        public static void ZapisKonfigSoubor(IEnumerable<string> radky, string korenovaSlozka)
        {
            // Zápis do dočasného souboru pro prevenci poškození dat při výpadku
            string docasny = KonfigSoubor + ".tmp";
            File.WriteAllLines(docasny, radky);

            // Nahrazení původního souboru novým dočasným souborem
            if (File.Exists(KonfigSoubor))
                File.Replace(docasny, KonfigSoubor, null);
            else
                File.Move(docasny, KonfigSoubor);

            // Synchronizace záložní kopie v datovém adresáři
            if (!string.IsNullOrWhiteSpace(korenovaSlozka))
            {
                string cestaKZaloze = ZalohaKonfigu(korenovaSlozka);
                Directory.CreateDirectory(Path.GetDirectoryName(cestaKZaloze)!);
                File.Copy(KonfigSoubor, cestaKZaloze, overwrite: true);
            }
        }

        /// <summary>
        /// Zapíše nebo aktualizuje jeden klíč v config.ini, aniž by smazal ostatní existující klíče.
        /// </summary>
        public void UlozKlic(string klic, string hodnota)
        {
            // Čtení a zápis konfigurace pod datovým zámkem, aby se souběžné změny nepřepsaly
            DatovyZamek.Proved(() =>
            {
                var radky = File.Exists(KonfigSoubor)
                    ? File.ReadAllLines(KonfigSoubor).ToList()
                    : [];

                bool nalezeno = false;
                // Hledání existujícího klíče a jeho aktualizace
                for (int i = 0; i < radky.Count; i++)
                {
                    if (radky[i].TrimStart().StartsWith(klic + "="))
                    {
                        radky[i] = $"{klic}={hodnota}";
                        nalezeno = true;
                        break;
                    }
                }

                // Pokud klíč neexistoval, přidáme jej na konec
                if (!nalezeno)
                    radky.Add($"{klic}={hodnota}");

                ZapisKonfigSoubor(radky, KorenovaSlozka);
            });
        }

        /// <summary>
        /// Vrátí cestu k záloze config.ini uložené v datové složce uživatele.
        /// </summary>
        public static string ZalohaKonfigu(string korenovaSlozka)
            => Path.Combine(korenovaSlozka, "Zalohy", "config.ini.bak");

        /// <summary>
        /// Načte nastavení záloh z config.ini: cestu k externí záloze a zapnutí automatické zálohy.
        /// </summary>
        public void NactiNastaveniZalohy()
        {
            var hodnoty = NactiKlicoveHodnoty();

            if (hodnoty.TryGetValue("externiZaloha", out var cesta) && !string.IsNullOrWhiteSpace(cesta))
                ExterniZalohaSlozka = cesta;

            if (hodnoty.TryGetValue("automatickaZaloha", out var automaticka))
                automatickaZalohaZapnuta = automaticka.Trim() != "0";
        }

        /// <summary>
        /// Nastaví novou cestu pro externí zálohu a uloží ji do konfiguračního souboru.
        /// </summary>
        public void NastavitExterniZalohuCestu(string cesta)
        {
            ExterniZalohaSlozka = string.IsNullOrWhiteSpace(cesta) ? null : cesta;
            UlozKlic("externiZaloha", ExterniZalohaSlozka ?? "");
        }

        /// <summary>
        /// Zapne nebo vypne automatickou zálohu na pozadí a uloží volbu do konfiguračního souboru.
        /// </summary>
        public void NastavitAutomatickouZalohu(bool zapnuto)
        {
            automatickaZalohaZapnuta = zapnuto;
            UlozKlic("automatickaZaloha", zapnuto ? "1" : "0");
        }
    }
}