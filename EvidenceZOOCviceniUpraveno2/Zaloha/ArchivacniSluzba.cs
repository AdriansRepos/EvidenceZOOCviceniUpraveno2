using EvidenceZOOCviceniUpraveno2.Data.Repozitare;
using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Entity;

namespace EvidenceZOOCviceniUpraveno2.Zaloha
{
    /// <summary>
    /// Zajišťuje automatickou roční archivaci historických dat ZOO
    /// a aplikuje retenční pravidla pro promazávání starých souborů.
    /// Neobsahuje žádný výstup do konzole, průběh vrací jako seznam zpráv.
    /// </summary>
    class ArchivacniSluzba(Zoo zoo)
    {
        private readonly Zoo zoo = zoo;

        // -----------------------------
        // ROČNÍ ARCHIVACE DAT
        // -----------------------------

        /// <summary>
        /// Zkontroluje, zda je potřeba provést roční archivaci dat.
        /// Volá se jednou při startu aplikace.
        /// </summary>
        /// <returns>Zprávy o průběhu archivace k zobrazení volající vrstvou.</returns>
        public List<ZpravaOperaceDto> ZkontrolujRocniArchivaci()
        {
            List<ZpravaOperaceDto> zpravy = [];

            // Zajištění existence cílové složky pro archiv
            Directory.CreateDirectory(zoo.Konfigurace.ArchivSlozka);

            int aktualniRok = DateTime.Now.Year;
            int posledniArchivovanyRok = NactiPosledniArchivovanyRok();

            // Pokud systém běží poprvé, nastaví se jako výchozí bod minulý rok a ukončí se
            if (posledniArchivovanyRok == 0)
            {
                zoo.Konfigurace.UlozKlic("posledniArchivovanyRok", (aktualniRok - 1).ToString());
                return zpravy;
            }

            // Postupná archivace všech nearchivovaných let až do předchozího roku
            while (posledniArchivovanyRok < aktualniRok - 1)
            {
                int rokKArchivaci = posledniArchivovanyRok + 1;
                ArchivujRok(rokKArchivaci, zpravy);
                posledniArchivovanyRok = rokKArchivaci;
                zoo.Konfigurace.UlozKlic("posledniArchivovanyRok", posledniArchivovanyRok.ToString());
            }

            // Aplikace skartace starých dat dle zákonných a interních lhůt
            VycistiStareArchivy(aktualniRok, zpravy);

            return zpravy;
        }

        /// <summary>
        /// Načte z konfigurace rok, kdy proběhla poslední úspěšná archivace.
        /// </summary>
        private static int NactiPosledniArchivovanyRok()
        {
            var hodnoty = KonfiguraceRepository.NactiKlicoveHodnoty();
            if (hodnoty.TryGetValue("posledniArchivovanyRok", out var hodnota)
                && int.TryParse(hodnota, out int rok))
                return rok;

            return 0;
        }

        /// <summary>
        /// Provede odzálohování všech klíčových datových modulů pro zadaný rok.
        /// </summary>
        private void ArchivujRok(int rok, List<ZpravaOperaceDto> zpravy)
        {
            ArchivujSoubor(zoo.Zamestnanci.SouborZamestnanci, "zamestnanci", rok, zpravy);
            ArchivujSlozku(zoo.Zvirata.SlozkaZvirat, "zvirata", rok, zpravy);
            ArchivujSoubor(zoo.Sklad.SouborSkladu, "sklad", rok, zpravy);
            ArchivujSoubor(zoo.Sklad.SouborHistorie, "sklad_historie", rok, zpravy);
            ArchivujSoubor(zoo.Pokladna.SouborPokladny, "pokladna", rok, zpravy);
            ArchivujSoubor(zoo.Logy.SouborAuditLogu, "audit", rok, zpravy);
            ArchivujSoubor(zoo.Logy.SouborTechnickehoLogu, "technicky_log", rok, zpravy);

            zpravy.Add(ZpravaOperaceDto.Uspech($"Data za rok {rok} byla archivována do složky: {zoo.Konfigurace.ArchivSlozka}"));
        }

        /// <summary>
        /// Zkopíruje konkrétní JSON soubor do archivní složky s ročním razítkem.
        /// </summary>
        private void ArchivujSoubor(string zdrojovySoubor, string nazevBaze, int rok, List<ZpravaOperaceDto> zpravy)
        {
            if (!File.Exists(zdrojovySoubor))
                return;

            string cil = Path.Combine(zoo.Konfigurace.ArchivSlozka, $"{nazevBaze}_{rok}.json");

            try
            {
                File.Copy(zdrojovySoubor, cil, overwrite: true);
            }
            catch (Exception ex)
            {
                zpravy.Add(ZpravaOperaceDto.Varovani($"Chyba při archivaci souboru '{nazevBaze}' za rok {rok}: {ex.Message}"));
            }
        }

        /// <summary>
        /// Zkopíruje celou složku (např. zvířata) do archivního adresáře.
        /// </summary>
        private void ArchivujSlozku(string zdrojovaSlozka, string nazevPodslozky, int rok, List<ZpravaOperaceDto> zpravy)
        {
            if (!Directory.Exists(zdrojovaSlozka))
                return;

            string cil = Path.Combine(zoo.Konfigurace.ArchivSlozka, $"{nazevPodslozky}_{rok}");

            try
            {
                Directory.CreateDirectory(cil);
                foreach (string soubor in Directory.GetFiles(zdrojovaSlozka, "*.json"))
                {
                    string cilovySoubor = Path.Combine(cil, Path.GetFileName(soubor));
                    File.Copy(soubor, cilovySoubor, overwrite: true);
                }
            }
            catch (Exception ex)
            {
                zpravy.Add(ZpravaOperaceDto.Varovani($"Chyba při archivaci složky '{nazevPodslozky}' za rok {rok}: {ex.Message}"));
            }
        }

        /// <summary>
        /// Prochází archivní složku a promazává data po uplynutí retenční lhůty.
        /// HR/Mzdy = 30 let, Audit = trvale, Ostatní = 5 let.
        /// </summary>
        private void VycistiStareArchivy(int aktualniRok, List<ZpravaOperaceDto> zpravy)
        {
            if (!Directory.Exists(zoo.Konfigurace.ArchivSlozka))
                return;

            // 1. Čištění jednotlivých archivních JSON souborů
            foreach (string soubor in Directory.GetFiles(zoo.Konfigurace.ArchivSlozka, "*_*.json"))
            {
                string jmenoSouboru = Path.GetFileNameWithoutExtension(soubor);

                // Auditní log se z retenční politiky vyjímá - jde o trvalý doklad
                if (jmenoSouboru.StartsWith("audit_"))
                    continue;

                int podtrzitko = jmenoSouboru.LastIndexOf('_');
                if (podtrzitko < 0) continue;

                if (!int.TryParse(jmenoSouboru[(podtrzitko + 1)..], out int rokSouboru))
                    continue;

                // Zaměstnanecká/mzdová data podléhají zákonné retenční lhůtě 30 let,
                // ostatní data (zvířata, sklad, pokladna) jen 5 let.
                int hraniceRoku = jmenoSouboru.StartsWith("zamestnanci_") ? 30 : 5;

                if (aktualniRok - rokSouboru > hraniceRoku)
                {
                    try
                    {
                        File.Delete(soubor);
                        zpravy.Add(ZpravaOperaceDto.Informace($"Starý archivní soubor smazán: {Path.GetFileName(soubor)}"));
                    }
                    catch (Exception ex)
                    {
                        zpravy.Add(ZpravaOperaceDto.Varovani($"Nepodařilo se smazat archivní soubor {Path.GetFileName(soubor)}: {ex.Message}"));
                    }
                }
            }

            // 2. Čištění starých archivních složek (např. zvirata_2026/)
            foreach (string slozka in Directory.GetDirectories(zoo.Konfigurace.ArchivSlozka, "zvirata_*"))
            {
                string nazevSlozky = Path.GetFileName(slozka);
                int podtrzitko = nazevSlozky.LastIndexOf('_');
                if (podtrzitko < 0) continue;

                if (!int.TryParse(nazevSlozky[(podtrzitko + 1)..], out int rokSlozky))
                    continue;

                // Složky zvířat držíme 5 let
                if (aktualniRok - rokSlozky > 5)
                {
                    try
                    {
                        Directory.Delete(slozka, recursive: true);
                        zpravy.Add(ZpravaOperaceDto.Informace($"Stará archivní složka smazána: {nazevSlozky}"));
                    }
                    catch (Exception ex)
                    {
                        zpravy.Add(ZpravaOperaceDto.Varovani($"Nepodařilo se smazat archivní složku {nazevSlozky}: {ex.Message}"));
                    }
                }
            }
        }
    }
}