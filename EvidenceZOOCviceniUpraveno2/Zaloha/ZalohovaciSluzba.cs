using System.Globalization;
using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;
using EvidenceZOOCviceniUpraveno2.Data.Repozitare;
using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Entity;

namespace EvidenceZOOCviceniUpraveno2.Zaloha
{
    /// <summary>
    /// Zálohuje celý datový adresář ZOO do verzovaných snímků v místním úložišti (LocalAppData)
    /// a na volitelné externí médium. Slouží pro ruční, automatickou i závěrečnou zálohu.
    /// Neobsahuje žádný výstup do konzole, průběh vrací jako seznam zpráv.
    ///
    /// Záloha má dvě fáze:
    /// 1. Konzistentní snímek dat do místního úložiště pod datovým zámkem (rychlé, lokální disk).
    /// 2. Kopie tohoto snímku na externí médium mimo zámek, aby pomalá nebo nedostupná
    ///    externí cesta nikdy nezablokovala běžnou práci s daty.
    /// </summary>
    class ZalohovaciSluzba(Zoo zoo)
    {
        // Pravidla uchovávání verzí (obdoba retenčních pravidel v ArchivacniSluzba):
        // zachová se nejnovějších N snímků a navíc nejnovější snímek z každého z posledních D dní.
        private const int PocetNejnovejsichSnimku = 10;
        private const int PocetDniDennichSnimku = 7;

        private const string PredponaSnimku = "Snimek_";
        private const string FormatCasu = "yyyy-MM-dd_HH-mm-ss";

        // Zabraňuje souběhu dvou záloh (ruční, automatická a závěrečná při ukončení).
        private static readonly object zalohaZamek = new();

        private readonly Zoo zoo = zoo;

        /// <summary>
        /// Provede zálohu celé datové složky (Data/). Pokud právě běží jiná záloha a nepodaří se
        /// na ni počkat po zadanou dobu, nic se neprovede a výsledek je neúspěšný.
        /// </summary>
        /// <param name="cekani">Jak dlouho čekat na dokončení jiné běžící zálohy (výchozí 30 sekund).</param>
        public VysledekZalohy ProvedZalohu(TimeSpan? cekani = null)
        {
            List<ZpravaOperaceDto> zpravy = [];

            if (!Monitor.TryEnter(zalohaZamek, cekani ?? TimeSpan.FromSeconds(30)))
            {
                zpravy.Add(ZpravaOperaceDto.Informace("Jiná záloha právě probíhá, zkuste to prosím za chvíli."));
                return new VysledekZalohy(false, zpravy);
            }

            try
            {
                string zdroj = Path.Combine(zoo.Konfigurace.KorenovaSlozka, "Data");

                if (!Directory.Exists(zdroj))
                {
                    zpravy.Add(ZpravaOperaceDto.Informace("Datová složka neexistuje, není co zálohovat."));
                    return new VysledekZalohy(true, zpravy);
                }

                string? externi = zoo.Konfigurace.ExterniZalohaSlozka;
                string mistniSlozka = KonfiguraceRepository.NouzovaZalohaSlozka;
                string nazevSnimku = UrciNazevSnimku(mistniSlozka);
                string snimek = Path.Combine(mistniSlozka, nazevSnimku);

                // 1. Konzistentní snímek dat pod datovým zámkem
                try
                {
                    DatovyZamek.Proved(() => KopirovatSlozku(zdroj, snimek));
                    zpravy.Add(ZpravaOperaceDto.Uspech($"Vytvořen snímek dat (nouzové zálohy) do: {snimek}"));
                }
                catch (Exception ex)
                {
                    // Neúplný snímek se nesmí zachovat
                    SmazSlozku(snimek);
                    zpravy.Add(ZpravaOperaceDto.Varovani($"Chyba při vytváření nouzové zálohy: {ex.Message}"));
                    return new VysledekZalohy(false, zpravy);
                }

                VycistiStareSnimky(mistniSlozka, zpravy);

                // 2. Kopie snímku na externí médium mimo datový zámek
                bool uspech = true;

                if (!string.IsNullOrWhiteSpace(externi))
                    uspech = ZkopirujNaExterni(snimek, nazevSnimku, externi, zpravy);
                else
                    zpravy.Add(ZpravaOperaceDto.Informace(
                        "Externí záloha není nastavena (menu → Nastavit cestu k externí záloze)."));

                return new VysledekZalohy(uspech, zpravy);
            }
            finally
            {
                Monitor.Exit(zalohaZamek);
            }
        }

        private static bool ZkopirujNaExterni(string snimek, string nazevSnimku, string externi, List<ZpravaOperaceDto> zpravy)
        {
            string cil = Path.Combine(externi, nazevSnimku);

            try
            {
                KopirovatSlozku(snimek, cil);
                zpravy.Add(ZpravaOperaceDto.Uspech($"Vytvořen snímek dat (externí zálohy) do: {cil}"));
            }
            catch (Exception ex)
            {
                SmazSlozku(cil);
                zpravy.Add(ZpravaOperaceDto.Varovani($"Chyba při vytváření externí zálohy: {ex.Message}"));
                return false;
            }

            VycistiStareSnimky(externi, zpravy);
            return true;
        }

        /// <summary>
        /// Určí jedinečný název nového snímku podle aktuálního času.
        /// </summary>
        private static string UrciNazevSnimku(string slozka)
        {
            string zaklad = PredponaSnimku + DateTime.Now.ToString(FormatCasu, CultureInfo.InvariantCulture);
            string nazev = zaklad;
            int poradi = 2;

            while (Directory.Exists(Path.Combine(slozka, nazev)))
            {
                nazev = $"{zaklad}_{poradi++}";
            }

            return nazev;
        }

        /// <summary>
        /// Smaže snímky, které nespadají do pravidel uchování. Selhání mazání hlásí jen varováním.
        /// </summary>
        private static void VycistiStareSnimky(string slozka, List<ZpravaOperaceDto> zpravy)
        {
            try
            {
                if (!Directory.Exists(slozka))
                    return;

                var snimky = Directory.GetDirectories(slozka, PredponaSnimku + "*")
                    .Select(cesta => (Cesta: cesta, Cas: ZjistiCasSnimku(cesta)))
                    .Where(s => s.Cas.HasValue)
                    .Select(s => (s.Cesta, Cas: s.Cas!.Value))
                    .OrderByDescending(s => s.Cas)
                    .ToList();

                // Nejnovějších N snímků
                HashSet<string> zachovat = [.. snimky.Take(PocetNejnovejsichSnimku).Select(s => s.Cesta)];

                // Nejnovější snímek z každého z posledních D dní (seznam je řazen od nejnovějšího)
                DateTime hranice = DateTime.Today.AddDays(-(PocetDniDennichSnimku - 1));
                foreach (var den in snimky.Where(s => s.Cas.Date >= hranice).GroupBy(s => s.Cas.Date))
                {
                    zachovat.Add(den.First().Cesta);
                }

                foreach (var snimek in snimky.Where(s => !zachovat.Contains(s.Cesta)))
                {
                    try
                    {
                        Directory.Delete(snimek.Cesta, recursive: true);
                    }
                    catch (Exception ex)
                    {
                        zpravy.Add(ZpravaOperaceDto.Varovani(
                            $"Nepodařilo se smazat starý snímek zálohy '{Path.GetFileName(snimek.Cesta)}': {ex.Message}"));
                    }
                }
            }
            catch (Exception ex)
            {
                zpravy.Add(ZpravaOperaceDto.Varovani($"Chyba při mazání starých záloh v '{slozka}': {ex.Message}"));
            }
        }

        private static DateTime? ZjistiCasSnimku(string cesta)
        {
            string nazev = Path.GetFileName(cesta);

            if (nazev.Length < PredponaSnimku.Length + FormatCasu.Length)
                return null;

            string cast = nazev.Substring(PredponaSnimku.Length, FormatCasu.Length);

            return DateTime.TryParseExact(cast, FormatCasu, CultureInfo.InvariantCulture, DateTimeStyles.None, out var cas)
                ? cas
                : null;
        }

        private static void SmazSlozku(string cesta)
        {
            try
            {
                if (Directory.Exists(cesta))
                    Directory.Delete(cesta, recursive: true);
            }
            catch
            {
                // Úklid neúplného snímku je best-effort, původní chyba se hlásí volajícímu
            }
        }

        /// <summary>
        /// Rekurzivně zkopíruje obsah zdrojové složky (včetně podsložek) do cílové složky.
        /// Dočasné soubory (.tmp) se nekopírují.
        /// </summary>
        private static void KopirovatSlozku(string zdroj, string cil)
        {
            Directory.CreateDirectory(cil);

            foreach (string soubor in Directory.GetFiles(zdroj))
            {
                if (soubor.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    continue;

                File.Copy(soubor, Path.Combine(cil, Path.GetFileName(soubor)), overwrite: true);
            }

            foreach (string podslozka in Directory.GetDirectories(zdroj))
            {
                KopirovatSlozku(podslozka, Path.Combine(cil, Path.GetFileName(podslozka)));
            }
        }
    }
}
