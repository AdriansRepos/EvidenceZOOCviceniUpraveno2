using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;
using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using EvidenceZOOCviceniUpraveno2.Enumy;
using System.Text.Json;

namespace EvidenceZOOCviceniUpraveno2.Data.Repozitare
{
    /// <summary>
    /// Repozitář zodpovědný výhradně za načítání, uchovávání a zápis auditních a technických logů do JSON souborů.
    /// </summary>
    class LogyRepository(string korenovaSlozka)
    {
        private readonly string korenovaSlozka = korenovaSlozka;

        /// <summary>
        /// Seznam zaznamenaných auditních událostí.
        /// </summary>
        public List<AuditZaznam> AuditLog { get; internal set; } = [];

        /// <summary>
        /// Seznam zaznamenaných technických systémových logů.
        /// </summary>
        public List<TechnickyZaznam> TechnickyLog { get; internal set; } = [];

        /// <summary> Cesta k souboru auditního logu. </summary>
        public string SouborAuditLogu => Path.Combine(korenovaSlozka, "Data", "Log", "audit.json");

        /// <summary> Cesta k souboru technického logu. </summary>
        public string SouborTechnickehoLogu => Path.Combine(korenovaSlozka, "Data", "Log", "technicky.json");

        /// <summary> Cesta k záložnímu souboru auditního logu. </summary>
        private string ZalohaAuditLogu => Path.Combine(korenovaSlozka, "Zalohy", "Log", "audit.json.bak");

        /// <summary> Cesta k záložnímu souboru technického logu. </summary>
        private string ZalohaTechnickehoLogu => Path.Combine(korenovaSlozka, "Zalohy", "Log", "technicky.json.bak");

        // Konfigurace JSON serializace
        private static readonly JsonSerializerOptions Options = new();

        private static readonly JsonSerializerOptions OptionsIndented = new()
        {
            WriteIndented = true // Formátování s odsazením pro lepší čitelnost
        };

        /// <summary>
        /// Událost vyvolaná, když se nepodaří zapsat log na disk. Zápis logu záměrně nevyhazuje výjimku,
        /// aby selhání logování nepřerušilo hlavní operaci. Odběratel (UI) zobrazí text varování.
        /// </summary>
        public event Action<string>? ZapisSelhal;

        /// <summary>
        /// Načte auditní i technické logy ze souborů na disku. Při poškození automaticky použije zálohu.
        /// </summary>
        /// <returns>Zprávy o průběhu načítání k zobrazení volající vrstvou.</returns>
        public List<ZpravaOperaceDto> Nacti()
        {
            List<ZpravaOperaceDto> zpravy = [];

            // Načtení auditního logu pomocí obecného pomocníka
            AuditLog = SouborovyPomocnik.NactiZeSouboru(
                SouborAuditLogu, ZalohaAuditLogu,
                json => JsonSerializer.Deserialize<List<AuditZaznam>>(json, Options) ?? [],
                "auditního logu", zpravy);

            // Načtení technického logu
            TechnickyLog = SouborovyPomocnik.NactiZeSouboru(
                SouborTechnickehoLogu, ZalohaTechnickehoLogu,
                json => JsonSerializer.Deserialize<List<TechnickyZaznam>>(json, Options) ?? [],
                "technického logu", zpravy);

            return zpravy;
        }

        /// <summary>
        /// Přidá nový záznam do auditního logu a ihned uplatní persistentní zápis na disk.
        /// </summary>
        public void ZapisAudit(AuditZaznam zaznam)
        {
            // Logy zapisuje hlavní vlákno i záloha na pozadí, proto vždy pod datovým zámkem
            DatovyZamek.Proved(() =>
            {
                AuditLog.Add(zaznam);
                UlozLog(AuditLog, SouborAuditLogu, ZalohaAuditLogu, "auditního logu");
            });
        }

        /// <summary>
        /// Vytvoří a uloží nový technický záznam s danou úrovní a zprávou.
        /// </summary>
        public void ZapisTechnickyLog(UrovenLogu uroven, string zprava)
        {
            DatovyZamek.Proved(() =>
            {
                TechnickyLog.Add(new TechnickyZaznam(uroven, zprava, DateTime.Now));
                UlozLog(TechnickyLog, SouborTechnickehoLogu, ZalohaTechnickehoLogu, "technického logu");
            });
        }

        /// <summary>
        /// Zapíše log na disk. Selhání nepropaguje jako výjimku, ale oznámí je přes událost <see cref="ZapisSelhal"/>.
        /// </summary>
        private void UlozLog<T>(T data, string soubor, string zaloha, string popisProHlasky)
        {
            try
            {
                string json = JsonSerializer.Serialize(data, OptionsIndented);
                SouborovyPomocnik.ZapisSouborSeZalohou(soubor, zaloha, json);
            }
            catch (Exception ex)
            {
                ZapisSelhal?.Invoke($"Chyba při ukládání ({popisProHlasky}): {ex.Message}");
            }
        }
    }
}