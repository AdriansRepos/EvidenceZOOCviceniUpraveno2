using System.Text.Json;
using EvidenceZOOCviceniUpraveno2.DTO;

namespace EvidenceZOOCviceniUpraveno2.Data.PomocneTridy
{
    /// <summary>
    /// Statická pomocná třída poskytující bezpečné metody pro manipulaci se soubory.
    /// Zajišťuje odolnost vůči haváriím (crash-safety) a automatickou obnovu ze záloh.
    /// Neobsahuje žádný výstup do konzole, hlášení o průběhu načítání přidává do předaného seznamu zpráv.
    /// </summary>
    static class SouborovyPomocnik
    {
        /// <summary>
        /// Pokusí se načíst seznam dat z primárního souboru. Pokud soubor chybí nebo je poškozený,
        /// automaticky zahájí obnovu ze záložního souboru. Zprávy o obnově a chybách přidává do <paramref name="zpravy"/>.
        /// </summary>
        public static List<T> NactiZeSouboru<T>(string hlavniSoubor, string zalohaSoubor,
            Func<string, List<T>> deserializace, string popisProHlasky, List<ZpravaOperaceDto> zpravy)
        {
            // Pokud chybí hlavní soubor, ale záloha existuje, provede její kopii
            if (!File.Exists(hlavniSoubor) && File.Exists(zalohaSoubor))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(hlavniSoubor)!);
                File.Copy(zalohaSoubor, hlavniSoubor);
                zpravy.Add(ZpravaOperaceDto.Uspech($"Soubor {popisProHlasky} obnoven ze zálohy."));
            }

            if (!File.Exists(hlavniSoubor))
                return [];

            try
            {
                string json = File.ReadAllText(hlavniSoubor);
                return deserializace(json);
            }
            catch (Exception ex)
            {
                zpravy.Add(ZpravaOperaceDto.Varovani($"Chyba při načítání {popisProHlasky}: {ex.Message}"));
                // Přechod na záložní plán – načtení ze zálohy
                return NactiZeZalohy(zalohaSoubor, deserializace, popisProHlasky, zpravy);
            }
        }

        /// <summary>
        /// Zajišťuje záložní načtení dat, pokud selhalo čtení z primárního souboru.
        /// </summary>
        public static List<T> NactiZeZalohy<T>(string zalohaSoubor,
            Func<string, List<T>> deserializace, string popisProHlasky, List<ZpravaOperaceDto> zpravy)
        {
            if (!File.Exists(zalohaSoubor))
            {
                zpravy.Add(ZpravaOperaceDto.Varovani($"!!! POZOR: Data ({popisProHlasky}) se nepodařilo načíst ani ze zálohy !!!"));
                return [];
            }

            try
            {
                string json = File.ReadAllText(zalohaSoubor);
                var data = deserializace(json);
                zpravy.Add(ZpravaOperaceDto.Uspech($"Data ({popisProHlasky}) úspěšně obnovena ze zálohy."));
                return data;
            }
            catch (Exception ex)
            {
                zpravy.Add(ZpravaOperaceDto.Varovani($"Záloha ({popisProHlasky}) je také poškozená: {ex.Message}"));
                return [];
            }
        }

        /// <summary>
        /// Načte jeden objekt (např. konfiguraci nebo ceník) z primárního souboru s obnovou ze zálohy.
        /// Pokud soubor chybí nebo ho nelze načíst ani ze zálohy, vrátí <paramref name="vychozi"/>.
        /// </summary>
        public static T NactiObjekt<T>(string hlavniSoubor, string zalohaSoubor, T vychozi,
            string popisProHlasky, List<ZpravaOperaceDto> zpravy) where T : class
        {
            // Pokud chybí hlavní soubor, ale záloha existuje, provede její kopii
            if (!File.Exists(hlavniSoubor) && File.Exists(zalohaSoubor))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(hlavniSoubor)!);
                File.Copy(zalohaSoubor, hlavniSoubor);
                zpravy.Add(ZpravaOperaceDto.Uspech($"Soubor {popisProHlasky} obnoven ze zálohy."));
            }

            if (!File.Exists(hlavniSoubor))
                return vychozi;

            try
            {
                string json = File.ReadAllText(hlavniSoubor);
                return JsonSerializer.Deserialize<T>(json) ?? vychozi;
            }
            catch (Exception ex)
            {
                zpravy.Add(ZpravaOperaceDto.Varovani($"Chyba při načítání {popisProHlasky}: {ex.Message}"));

                // Pokus o záchranu načtením ze záložního souboru
                if (!File.Exists(zalohaSoubor))
                    return vychozi;

                try
                {
                    string json = File.ReadAllText(zalohaSoubor);
                    var data = JsonSerializer.Deserialize<T>(json) ?? vychozi;
                    zpravy.Add(ZpravaOperaceDto.Uspech($"Data ({popisProHlasky}) úspěšně obnovena ze zálohy."));
                    return data;
                }
                catch (Exception exZaloha)
                {
                    zpravy.Add(ZpravaOperaceDto.Varovani(
                        $"Záloha ({popisProHlasky}) je také poškozená, používám výchozí hodnoty: {exZaloha.Message}"));
                    return vychozi;
                }
            }
        }

        /// <summary>
        /// Provede zápis dat do dočasného souboru (.tmp) a následně atomicky nahradí cílový soubor,
        /// přičemž původní verzi přesune do záložního souboru.
        /// </summary>
        public static void ZapisSouborSeZalohou(string cilovySoubor, string zalohovySoubor, string obsah)
        {
            // Zápis pod datovým zámkem, aby záloha na pozadí nekopírovala soubor uprostřed výměny
            DatovyZamek.Proved(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(cilovySoubor)!);
                Directory.CreateDirectory(Path.GetDirectoryName(zalohovySoubor)!);

                // Zápis do dočasného souboru zamezuje poškození souboru v případě přerušení procesu
                string docasny = cilovySoubor + ".tmp";
                File.WriteAllText(docasny, obsah);

                // Výměna dočasného souboru za cílový se zachováním zálohy
                if (File.Exists(cilovySoubor))
                    File.Replace(docasny, cilovySoubor, zalohovySoubor);
                else
                    File.Move(docasny, cilovySoubor);
            });
        }
    }
}
