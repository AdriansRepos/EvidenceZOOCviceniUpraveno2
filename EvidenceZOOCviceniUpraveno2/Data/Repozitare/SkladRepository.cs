using System.Text.Json;
using EvidenceZOOCviceniUpraveno2.Data.PomocneTridy;
using EvidenceZOOCviceniUpraveno2.Entity;
using BarevneVypisyHelper;

namespace EvidenceZOOCviceniUpraveno2.Data.Repozitare
{
    /// <summary>
    /// Repozitář zajišťující perzistenci skladových zásob a kompletace historie skladových pohybů.
    /// </summary>
    class SkladRepository(string korenovaSlozka)
    {
        private readonly string korenovaSlozka = korenovaSlozka;

        /// <summary> Seznam aktuálních položek na skladě. </summary>
        public List<SkladovaPolozka> Sklad { get; internal set; } = [];

        /// <summary> Historie všech proběhlých skladových pohybů (příjmy, výdeje). </summary>
        public List<SkladovyPohyb> SkladovaHistorie { get; internal set; } = [];

        /// <summary> Konfigurace generování čísel skladových položek. </summary>
        public CisloSkladovePolozkyKonfigurace CisloKonfigurace { get; internal set; } = new();

        /// <summary> Cesta k souboru se stavem skladu. </summary>
        public string SouborSkladu => Path.Combine(korenovaSlozka, "Data", "Sklad", "sklad.json");

        /// <summary> Cesta k souboru s historií skladu. </summary>
        public string SouborHistorie => Path.Combine(korenovaSlozka, "Data", "Sklad", "sklad_historie.json");

        private string SouborCisla => Path.Combine(korenovaSlozka, "Data", "Sklad", "cislovani.json");
        private string ZalohaCisla => Path.Combine(korenovaSlozka, "Zalohy", "Sklad", "cislovani.json.bak");
        private string ZalohaSkladu => Path.Combine(korenovaSlozka, "Zalohy", "Sklad", "sklad.json.bak");
        private string ZalohaHistorie => Path.Combine(korenovaSlozka, "Zalohy", "Sklad", "sklad_historie.json.bak");

        private static readonly JsonSerializerOptions SkladOptions = new();

        private static readonly JsonSerializerOptions SkladOptionsIndented = new()
        {
            WriteIndented = true
        };

        private static readonly JsonSerializerOptions HistorieOptions = new();

        private static readonly JsonSerializerOptions CisloOptionsIndented = new()
        {
            WriteIndented = true
        };

        private static readonly JsonSerializerOptions HistorieOptionsIndented = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// Načte položky skladu i jeho historii ze souborů.
        /// </summary>
        public void Nacti()
        {
            Sklad = SouborovyPomocnik.NactiZeSouboru(
                SouborSkladu, ZalohaSkladu,
                json => JsonSerializer.Deserialize<List<SkladovaPolozka>>(json, SkladOptions) ?? [],
                "skladu");

            SkladovaHistorie = SouborovyPomocnik.NactiZeSouboru(
                SouborHistorie, ZalohaHistorie,
                json => JsonSerializer.Deserialize<List<SkladovyPohyb>>(json, HistorieOptions) ?? [],
                "historie skladu");

            NactiCisloKonfiguraci();
        }

        /// <summary> Načte konfiguraci číslování skladových položek. </summary>
        private void NactiCisloKonfiguraci()
        {
            if (!File.Exists(SouborCisla) && File.Exists(ZalohaCisla))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SouborCisla)!);
                File.Copy(ZalohaCisla, SouborCisla);
            }

            if (!File.Exists(SouborCisla))
                return;

            try
            {
                string json = File.ReadAllText(SouborCisla);
                CisloKonfigurace = JsonSerializer.Deserialize<CisloSkladovePolozkyKonfigurace>(json) ?? new();
            }
            catch (Exception ex)
            {
                VypisyDoKonzole.VypisVarovani($"Chyba při načítání číslování skladových položek: {ex.Message}");
            }
        }

        /// <summary>
        /// Uloží stav číselné řady skladových položek.
        /// Výjimku záměrně nezachytává, aby o selhání zápisu věděla Transakce a provedla rollback.
        /// </summary>
        public void UlozCisloKonfiguraci()
        {
            string json = JsonSerializer.Serialize(CisloKonfigurace, CisloOptionsIndented);
            SouborovyPomocnik.ZapisSouborSeZalohou(SouborCisla, ZalohaCisla, json);
        }

        /// <summary>
        /// Uloží stav skladu na disk.
        /// Výjimku záměrně nezachytává, aby o selhání zápisu věděla Transakce a provedla rollback.
        /// </summary>
        public void UlozSklad()
        {
            string json = JsonSerializer.Serialize(Sklad, SkladOptionsIndented);
            SouborovyPomocnik.ZapisSouborSeZalohou(SouborSkladu, ZalohaSkladu, json);
        }

        /// <summary>
        /// Uloží historii skladových pohybů na disk.
        /// Výjimku záměrně nezachytává, aby o selhání zápisu věděla Transakce a provedla rollback.
        /// </summary>
        public void UlozHistorii()
        {
            string json = JsonSerializer.Serialize(SkladovaHistorie, HistorieOptionsIndented);
            SouborovyPomocnik.ZapisSouborSeZalohou(SouborHistorie, ZalohaHistorie, json);
        }

        /// <summary>
        /// Atomicky uloží sklad i jeho historii jako jednu logickou transakční jednotku. 
        /// Pokud uložení historie selže, vrátí stav skladu ze zálohy zpět pro zachování konzistence dat.
        /// </summary>
        public void UlozSkladSHistorii()
        {
            bool skladUlozen = false;

            try
            {
                // 1. Krok: Uložení stavu skladu
                string jsonSklad = JsonSerializer.Serialize(Sklad, SkladOptionsIndented);
                SouborovyPomocnik.ZapisSouborSeZalohou(SouborSkladu, ZalohaSkladu, jsonSklad);
                skladUlozen = true;

                // 2. Krok: Uložení historie skladu
                string jsonHistorie = JsonSerializer.Serialize(SkladovaHistorie, HistorieOptionsIndented);
                SouborovyPomocnik.ZapisSouborSeZalohou(SouborHistorie, ZalohaHistorie, jsonHistorie);
            }
            catch (Exception ex)
            {                
                VypisyDoKonzole.VypisVarovani($"Chyba při ukládání skladu/historie: {ex.Message}");                

                // Rollback skladu ze zálohy, pokud selhal zápis historie
                if (skladUlozen && File.Exists(ZalohaSkladu))
                    File.Copy(ZalohaSkladu, SouborSkladu, overwrite: true);

                throw;
            }
        }
    }
}