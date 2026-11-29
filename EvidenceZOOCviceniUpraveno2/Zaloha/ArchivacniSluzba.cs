using EvidenceZOOCviceniUpraveno2.Data.Repozitare;
using EvidenceZOOCviceniUpraveno2.Entity;
using BarevneVypisyHelper;

namespace EvidenceZOOCviceniUpraveno2.Zaloha
{
    /// <summary>
    /// Zajišťuje automatickou roční archivaci historických dat ZOO 
    /// a aplikuje retenční pravidla pro promazávání starých souborů.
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
        public void ZkontrolujRocniArchivaci()
        {
            // Zajištění existence cílové složky pro archiv
            Directory.CreateDirectory(zoo.Konfigurace.ArchivSlozka);

            int aktualniRok = DateTime.Now.Year;
            int posledniArchivovanyRok = NactiPosledniArchivovanyRok();

            // Pokud systém běží poprvé, nastaví se jako výchozí bod minulý rok a ukončí se
            if (posledniArchivovanyRok == 0)
            {
                zoo.Konfigurace.UlozKlic("posledniArchivovanyRok", (aktualniRok - 1).ToString());
                return;
            }

            // Postupná archivace všech nearchivovaných let až do předchozího roku
            while (posledniArchivovanyRok < aktualniRok - 1)
            {
                int rokKArchivaci = posledniArchivovanyRok + 1;
                ArchivujRok(rokKArchivaci);
                posledniArchivovanyRok = rokKArchivaci;
                zoo.Konfigurace.UlozKlic("posledniArchivovanyRok", posledniArchivovanyRok.ToString());
            }

            // Aplikace skartace starých dat dle zákonných a interních lhůt
            VycistiStareArchivy(aktualniRok);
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
        private void ArchivujRok(int rok)
        {
            ArchivujSoubor(zoo.Zamestnanci.SouborZamestnanci, "zamestnanci", rok);
            ArchivujSlozku(zoo.Zvirata.SlozkaZvirat, "zvirata", rok);
            ArchivujSoubor(zoo.Sklad.SouborSkladu, "sklad", rok);
            ArchivujSoubor(zoo.Sklad.SouborHistorie, "sklad_historie", rok);
            ArchivujSoubor(zoo.Pokladna.SouborPokladny, "pokladna", rok);
            ArchivujSoubor(zoo.Logy.SouborAuditLogu, "audit", rok);
            ArchivujSoubor(zoo.Logy.SouborTechnickehoLogu, "technicky_log", rok);

            VypisyDoKonzole.VypisUspech($"Data za rok {rok} byla archivována do složky: {zoo.Konfigurace.ArchivSlozka}");            
        }

        /// <summary>
        /// Zkopíruje konkrétní JSON soubor do archivní složky s ročním razítkem.
        /// </summary>
        private void ArchivujSoubor(string zdrojovySoubor, string nazevBaze, int rok)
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
                VypisyDoKonzole.VypisVarovani($"Chyba při archivaci souboru '{nazevBaze}' za rok {rok}: {ex.Message}");                
            }
        }

        /// <summary>
        /// Zkopíruje celou složku (např. zvířata) do archivního adresáře.
        /// </summary>
        private void ArchivujSlozku(string zdrojovaSlozka, string nazevPodslozky, int rok)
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
                VypisyDoKonzole.VypisVarovani($"Chyba při archivaci složky '{nazevPodslozky}' za rok {rok}: {ex.Message}");                
            }
        }

        /// <summary>
        /// Prochází archivní složku a promazává data po uplynutí retenční lhůty.
        /// HR/Mzdy = 30 let, Audit = trvale, Ostatní = 5 let.
        /// </summary>
        private void VycistiStareArchivy(int aktualniRok)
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
                if (podtrzitko < 0) 
                    continue;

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
                        VypisyDoKonzole.VypisInformaci($"Starý archivní soubor smazán: {Path.GetFileName(soubor)}");                        
                    }
                    catch (Exception ex)
                    {                        
                        VypisyDoKonzole.VypisVarovani($"Nepodařilo se smazat archivní soubor {Path.GetFileName(soubor)}: {ex.Message}");                        
                    }
                }
            }

            // 2. Čištění starých archivních složek (např. zvirata_2026/)
            foreach (string slozka in Directory.GetDirectories(zoo.Konfigurace.ArchivSlozka, "zvirata_*"))
            {
                string nazevSlozky = Path.GetFileName(slozka);
                int podtrzitko = nazevSlozky.LastIndexOf('_');
                if (podtrzitko < 0) 
                    continue;

                if (!int.TryParse(nazevSlozky[(podtrzitko + 1)..], out int rokSlozky))
                    continue;

                // Složky zvířat držíme 5 let
                if (aktualniRok - rokSlozky > 5)
                {
                    try
                    {
                        Directory.Delete(slozka, recursive: true);                        
                        VypisyDoKonzole.VypisInformaci($"Stará archivní složka smazána: {nazevSlozky}");                        
                    }
                    catch (Exception ex)
                    {                        
                        VypisyDoKonzole.VypisVarovani($"Nepodařilo se smazat archivní složku {nazevSlozky}: {ex.Message}");                        
                    }
                }
            }
        }
    }
}