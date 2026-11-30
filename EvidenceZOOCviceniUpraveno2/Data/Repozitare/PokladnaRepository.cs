using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;
using EvidenceZOOCviceniUpraveno2.DTO;
using EvidenceZOOCviceniUpraveno2.Entity;
using System.Text.Json;

namespace EvidenceZOOCviceniUpraveno2.Data.Repozitare
{
    /// <summary>
    /// Zodpovídá za perzistenci a správu pokladních pohybů a ceníku služeb/vstupného v ZOO.
    /// </summary>
    class PokladnaRepository(string korenovaSlozka)
    {
        private readonly string korenovaSlozka = korenovaSlozka;

        /// <summary> Seznam všech evidovaných pokladních transakcí. </summary>
        public List<PokladniPohyb> PokladniPohyby { get; internal set; } = [];

        /// <summary> Konfigurace generování unikátních čísel vstupenek. </summary>
        public CisloVstupenkyKonfigurace CisloKonfigurace { get; internal set; } = new();

        /// <summary> Aktuální ceník ZOO. </summary>
        public Cenik Cenik { get; internal set; } = new();

        /// <summary> Cesta k JSON souboru pokladních pohybů. </summary>
        public string SouborPokladny => Path.Combine(korenovaSlozka, "Data", "Ucetnictvi", "Pokladna", "pokladna.json");

        /// <summary> Cesta k JSON souboru ceníku. </summary>
        public string SouborCeniku => Path.Combine(korenovaSlozka, "Data", "Ucetnictvi", "Pokladna", "cenik.json");

        private string SouborCisla => Path.Combine(korenovaSlozka, "Data", "Ucetnictvi", "Pokladna", "cislovani.json");
        private string ZalohaCisla => Path.Combine(korenovaSlozka, "Zalohy", "Ucetnictvi", "Pokladna", "cislovani.json.bak");
        private string ZalohaPokladny => Path.Combine(korenovaSlozka, "Zalohy", "Ucetnictvi", "Pokladna", "pokladna.json.bak");
        private string ZalohaCeniku => Path.Combine(korenovaSlozka, "Zalohy", "Ucetnictvi", "Pokladna", "cenik.json.bak");

        private static readonly JsonSerializerOptions Options = new();

        private static readonly JsonSerializerOptions OptionsIndented = new()
        {
            WriteIndented = true
        };

        private static readonly JsonSerializerOptions CisloOptionsIndented = new()
        {
            WriteIndented = true
        };

        private static readonly JsonSerializerOptions CenikOptionsIndented = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// Načte data pokladny i ceníku ze souborů na disku.
        /// </summary>
        /// <returns>Zprávy o průběhu načítání k zobrazení volající vrstvou.</returns>
        public List<ZpravaOperaceDto> Nacti()
        {
            List<ZpravaOperaceDto> zpravy = [];

            PokladniPohyby = SouborovyPomocnik.NactiZeSouboru(
                SouborPokladny, ZalohaPokladny,
                json => JsonSerializer.Deserialize<List<PokladniPohyb>>(json, Options) ?? [],
                "pokladny", zpravy);

            Cenik = SouborovyPomocnik.NactiObjekt(SouborCeniku, ZalohaCeniku, Cenik, "ceníku", zpravy);
            CisloKonfigurace = SouborovyPomocnik.NactiObjekt(
                SouborCisla, ZalohaCisla, CisloKonfigurace, "číslování vstupenek", zpravy);

            return zpravy;
        }

        /// <summary>
        /// Uloží stav číselné řady vstupenek.
        /// Výjimku záměrně nezachytává, aby o selhání zápisu věděla Transakce a provedla rollback.
        /// </summary>
        public void UlozCisloKonfiguraci()
        {
            string json = JsonSerializer.Serialize(CisloKonfigurace, CisloOptionsIndented);
            SouborovyPomocnik.ZapisSouborSeZalohou(SouborCisla, ZalohaCisla, json);
        }

        /// <summary>
        /// Uloží seznam pokladních pohybů do souboru se současným zálohováním.
        /// Výjimku záměrně nezachytává, aby o selhání zápisu věděla Transakce a provedla rollback.
        /// </summary>
        public void UlozPokladnu()
        {
            string json = JsonSerializer.Serialize(PokladniPohyby, OptionsIndented);
            SouborovyPomocnik.ZapisSouborSeZalohou(SouborPokladny, ZalohaPokladny, json);
        }

        /// <summary>
        /// Uloží aktuální ceník do souboru a vytvoří jeho záložní kopii.
        /// Výjimku záměrně nezachytává, aby o selhání zápisu věděla Transakce a provedla rollback.
        /// </summary>
        public void UlozCenik()
        {
            string json = JsonSerializer.Serialize(Cenik, CenikOptionsIndented);
            SouborovyPomocnik.ZapisSouborSeZalohou(SouborCeniku, ZalohaCeniku, json);
        }
    }
}